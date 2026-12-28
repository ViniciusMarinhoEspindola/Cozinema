#!/usr/bin/env bash
# Updates the API contract that the web app uses, from the code of the API.
#
#   ./scripts/generate-api.sh           writes web/lib/api/openapi.json and schema.d.ts
#   ./scripts/generate-api.sh --check   only fails if openapi.json is outdated
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."

contract=web/lib/api/openapi.json
output=src/Cozinema.Api/obj/openapi

case "${1:-}" in
  "") check=false ;;
  --check) check=true ;;
  *)
    echo "Unknown option: $1" >&2
    exit 64
    ;;
esac

# The build skips the document when nothing changed since the last time, so it starts clean.
rm -rf "$output" src/Cozinema.Api/obj/*.OpenApiFiles.cache

# The API needs these settings to start, but reading its endpoints does not use them.
ConnectionStrings__Database="Host=unused;Username=unused" Site__Url="http://unused" \
  dotnet build src/Cozinema.Api --configuration Release --verbosity quiet \
  -p:OpenApiGenerateDocumentsOnBuild=true -p:OpenApiDocumentsDirectory=obj/openapi

# The same bytes on every system: LF, with one line break at the end.
printf '%s\n' "$(tr -d '\r' <"$output/openapi.json")" >"$output/normalized.json"

if [ "$check" = true ]; then
  if ! diff -u "$contract" "$output/normalized.json"; then
    echo "The API contract is outdated. Run ./scripts/generate-api.sh and commit the result." >&2
    exit 1
  fi
  exit 0
fi

mkdir -p "$(dirname "$contract")"
cp "$output/normalized.json" "$contract"
cd web
pnpm api:generate
