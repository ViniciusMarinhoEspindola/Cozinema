#!/usr/bin/env bash
# Starts the whole stack with Docker Compose and checks that it works.
# Uses its own project, volume and ports, so it does not touch the development stack.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."

export COMPOSE_PROJECT_NAME=cozinema-smoke
export WEB_PORT=3900 API_PORT=5980 DB_PORT=5932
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
query() { docker compose exec -T db psql --username cozinema --dbname cozinema --no-align --tuples-only --quiet --command "$1"; }

docker compose up --build --wait
expect "web" 200 "$(status "$web/")"
expect "live" 200 "$(status "$api/health/live")"
expect "ready" 200 "$(status "$api/health/ready")"

# The data must survive when the containers are recreated.
query "CREATE TABLE persistence_check (note text); INSERT INTO persistence_check VALUES ('kept');"
docker compose down
docker compose up --wait
expect "data after down and up" kept "$(query "SELECT note FROM persistence_check;")"

docker compose stop db
expect "live without database" 200 "$(status "$api/health/live")"
expect "ready without database" 503 "$(status "$api/health/ready")"

echo "Smoke test passed."
