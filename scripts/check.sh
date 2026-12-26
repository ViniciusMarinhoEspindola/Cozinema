#!/usr/bin/env bash
# Runs the same checks locally and in CI.
#
#   ./scripts/check.sh           everything (needs Docker for the integration tests)
#   ./scripts/check.sh --fast    skips the integration tests and the web build
#   ./scripts/check.sh --api     only the API; combines with --fast
#   ./scripts/check.sh --web     only the web app; combines with --fast
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."

fast=false
targets=()
for arg in "$@"; do
  case "$arg" in
    --fast) fast=true ;;
    --api | --web) targets+=("${arg#--}") ;;
    *)
      echo "Unknown option: $arg" >&2
      exit 64
      ;;
  esac
done
if [ ${#targets[@]} -eq 0 ]; then targets=(api web); fi

export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 NEXT_TELEMETRY_DISABLED=1

step() {
  echo "==> $1"
  shift
  "$@"
}

test_project() {
  dotnet test --no-build --configuration Release --project "tests/$1/$1.csproj"
}

# Release output does not clash with an API running from the Debug output.
check_api() {
  step "API: restore" dotnet restore --locked-mode
  step "API: formatting" dotnet format --no-restore --verify-no-changes
  step "API: build" dotnet build --no-restore --configuration Release
  step "API: contract" ./scripts/generate-api.sh --check
  step "API: domain tests" test_project Domain.Tests
  step "API: application tests" test_project Application.Tests
  step "API: architecture tests" test_project Architecture.Tests
  if [ "$fast" = false ]; then
    step "API: integration tests" test_project Api.IntegrationTests
  fi
}

check_web() {
  cd web
  step "Web: install" pnpm install --frozen-lockfile
  step "Web: formatting" pnpm format:check
  step "Web: API types" pnpm api:check
  step "Web: lint" pnpm lint
  step "Web: types" pnpm typecheck
  step "Web: unit tests" pnpm test
  if [ "$fast" = false ]; then
    step "Web: build" pnpm build
  fi
}

if [ ${#targets[@]} -eq 1 ]; then
  "check_${targets[0]}"
else
  # Runs both in parallel and prints each log whole, so the lines do not mix.
  logs=$(mktemp -d)
  trap 'rm -rf "$logs"' EXIT
  (check_api) >"$logs/api" 2>&1 &
  api=$!
  (check_web) >"$logs/web" 2>&1 &
  web=$!

  failed=()
  wait "$api" || failed+=(api)
  cat "$logs/api"
  wait "$web" || failed+=(web)
  cat "$logs/web"

  if [ ${#failed[@]} -gt 0 ]; then
    echo "FAILED: ${failed[*]}" >&2
    exit 1
  fi
fi

echo "All checks passed."
