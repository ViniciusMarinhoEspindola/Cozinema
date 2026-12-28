#!/usr/bin/env bash
# Starts the whole stack with Docker Compose and tests the site in a browser.
# Uses its own project, volume and ports, so it does not touch the development stack.
# Arguments go to Playwright, for example: ./scripts/browser-test.sh cook
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."

export COMPOSE_PROJECT_NAME=cozinema-browser
export WEB_PORT=3901 API_PORT=5981 DB_PORT=5933 LOGIN_PORT=3911
export COMPOSE_PATH_SEPARATOR=: COMPOSE_FILE=docker-compose.yml:web/e2e/fake-google/docker-compose.yml
export BASE_URL=http://localhost:$WEB_PORT

cleanup() {
  result=$?
  if [ "$result" -ne 0 ]; then docker compose logs --tail 50 || true; fi
  docker compose down --volumes || true
  exit "$result"
}
trap cleanup EXIT

docker compose up --build --wait
cd web
pnpm test:browser "$@"
cd ..
