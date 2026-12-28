#!/usr/bin/env bash
# Starts the whole stack with Docker Compose and checks that it works.
# Uses its own project, volume and ports, so it does not touch the development stack.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."

export COMPOSE_PROJECT_NAME=cozinema-smoke
export WEB_PORT=3900 API_PORT=5980 DB_PORT=5932
# Credentials from .env would change what the login answers.
export GOOGLE_CLIENT_ID="" GOOGLE_CLIENT_SECRET=""
web=http://127.0.0.1:$WEB_PORT
api=http://127.0.0.1:$API_PORT

cleanup() {
  result=$?
  if [ "$result" -ne 0 ]; then docker compose logs --tail 50 || true; fi
  docker compose down --volumes || true
  exit "$result"
}
trap cleanup EXIT

expect() {
  echo "$1: $3"
  if [ "$2" != "$3" ]; then
    echo "FAILED: $1, expected '$2'" >&2
    exit 1
  fi
}

status() { curl --silent --max-time 10 --output /dev/null --write-out '%{http_code}' "$1" || true; }
count_lines() { curl --silent --max-time 15 "$1" | grep -c "$2" || true; }
# The site answers 200 even when something is missing, so the text matters. How many lines have it
# does not: the page arrives in parts, and Next.js may repeat the text in the data it sends along.
shows() { if [ "$(count_lines "$1" "$2")" -gt 0 ]; then echo yes; else echo no; fi; }
query() { docker compose exec -T db psql --username cozinema --dbname cozinema --no-align --tuples-only --quiet --command "$1"; }

docker compose up --build --wait
expect "web" 200 "$(status "$web/")"
expect "live" 200 "$(status "$api/health/live")"
expect "ready" 200 "$(status "$api/health/ready")"

expect "tables" 10 "$(query "SELECT count(*) FROM pg_tables WHERE schemaname = 'public' AND tablename NOT LIKE '\_\_%';")"

expect "dishes" 7 "$(query "SELECT count(*) FROM dishes;")"
expect "public dish" 200 "$(status "$api/api/v1/dishes/onigiri")"
expect "search" 1 "$(curl --silent --max-time 10 "$api/api/v1/search?q=s%C3%A9rie%20friends%20temporada%205%20epis%C3%B3dio%209" | grep -c '"total":1,')"
expect "login without credentials" 302 "$(status "$web/api/v1/auth/login")"
expect "page of a login without credentials" yes "$(shows "$web/entrar?erro=indisponivel" 'não está disponível')"
expect "role of an unknown account" 1 "$(docker compose exec -T api dotnet Cozinema.Api.dll set-role nobody@example.com Administrator >/dev/null 2>&1; echo $?)"
expect "unknown dish" 404 "$(status "$api/api/v1/dishes/unknown")"

expect "dish on the site" yes "$(shows "$web/pratos/onigiri" 'Escolha a receita')"
expect "API through the site" 200 "$(status "$web/api/v1/dishes/onigiri")"
expect "internal address in the answers" 0 "$(curl --silent --max-time 10 --include "$web/api/v1/dishes/onigiri" | grep -c "api:8080" || true)"
expect "search on the site" yes "$(shows "$web/busca?q=lamen" 'href="/pratos/lamen-com-presunto"')"
expect "recipes in the sitemap" 14 "$(count_lines "$web/sitemap.xml" "<loc>http://localhost:$WEB_PORT/receitas/")"
expect "share image" 200 "$(status "$web/imagens/onigiri")"

# Only "migrate" may know the owner of the database.
expect "database settings of the seed" ConnectionStrings__Database \
  "$(docker inspect --format '{{range .Config.Env}}{{println .}}{{end}}' "$(docker compose ps --all --quiet seed)" | cut -d= -f1 | grep ConnectionStrings)"
expect "database settings of the API" ConnectionStrings__Database \
  "$(docker compose exec -T api printenv | cut -d= -f1 | grep ConnectionStrings)"
expect "database user of the API" cozinema_api \
  "$(docker compose exec -T api printenv ConnectionStrings__Database | grep -o 'Username=[^;]*' | cut -d= -f2)"

# The data must survive when the containers are recreated.
query "CREATE TABLE persistence_check (note text); INSERT INTO persistence_check VALUES ('kept');"
docker compose down
docker compose up --wait
expect "data after down and up" kept "$(query "SELECT note FROM persistence_check;")"

expect "dishes after a second seed" 7 "$(query "SELECT count(*) FROM dishes;")"

docker compose stop db
expect "live without database" 200 "$(status "$api/health/live")"
expect "ready without database" 503 "$(status "$api/health/ready")"
expect "dish without database" 503 "$(status "$api/api/v1/dishes/onigiri")"
expect "site without database" yes "$(shows "$web/pratos/onigiri" 'Não foi possível carregar')"
docker compose stop api
expect "sitemap without API" 500 "$(status "$web/sitemap.xml")"
expect "site without API" yes "$(shows "$web/pratos/onigiri" 'Não foi possível carregar')"

# Without its history, the first migration runs again and fails because the tables exist.
docker compose down
docker compose up --wait db
query 'DELETE FROM "__EFMigrationsHistory";'
if docker compose up --wait; then
  echo "FAILED: the stack started with a broken migration" >&2
  exit 1
fi
expect "running services after a broken migration" db "$(docker compose ps --status running --services)"
expect "reason in the log" 1 "$(docker compose logs migrate | grep -c "Command 'migrate' failed")"

echo "Smoke test passed."
