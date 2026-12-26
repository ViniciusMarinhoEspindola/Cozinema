#!/usr/bin/env bash
# Claude Code "Stop" hook: runs the fast checks when the code changed.
# Exit code 2 sends the failure back to Claude so it can fix the problem.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."

code=(src tests web '*.props' '*.slnx' '*.config' global.json .editorconfig scripts)

base=$(git merge-base HEAD main 2>/dev/null || git rev-parse HEAD)
changes=$(
  git diff "$base" -- "${code[@]}"
  git ls-files --others --exclude-standard -z -- "${code[@]}" | while IFS= read -r -d '' file; do
    echo "$file $(git hash-object -- "$file")"
  done
)
if [ -z "$changes" ]; then exit 0; fi

# Each state is checked once. This avoids repeated work after a success and a loop after a failure.
state=$(git hash-object --stdin <<<"$changes")
last=$(git rev-parse --git-path cozinema-last-check)
if [ -f "$last" ] && [ "$(cat "$last")" = "$state" ]; then exit 0; fi

result=0
output=$(./scripts/check.sh --fast 2>&1) || result=$?
echo "$state" >"$last"

if [ "$result" -ne 0 ]; then
  echo "scripts/check.sh --fast failed:" >&2
  tail -n 80 <<<"$output" >&2
  exit 2
fi
