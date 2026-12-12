#!/usr/bin/env bash
# Tests scripts/ci/check-wiki-links.sh against generated wiki folders.
# Run: scripts/tests/check-wiki-links.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/check-wiki-links.sh"
root="$(mktemp -d)"
trap 'rm -rf "$root"' EXIT
failures=0
wiki="https://github.com/owner/repo/wiki"

# expect <0|1> <description> <Home.md content> [<Other.md content>]
expect() {
  local folder="$root/$RANDOM$RANDOM" status=0
  mkdir -p "$folder/images"
  touch "$folder/images/S01.png"
  printf '%s\n' "$3" > "$folder/Home.md"
  if [ $# -ge 4 ]; then printf '%s\n' "$4" > "$folder/Other-page.md"; fi
  "$script" "$folder" owner/repo > /dev/null 2>&1 || status=$?
  if [ "$status" -ne "$1" ]; then
    echo "FAIL: $2 (exit $status, expected $1)"
    failures=$((failures + 1))
  else
    echo "ok: $2"
  fi
}

expect 0 "links to existing pages and images" "[Other]($wiki/Other-page) ![Shot](images/S01.png)" "[Home]($wiki)"
expect 0 "a link with an anchor" "[Other]($wiki/Other-page#a-section)" "x"
expect 0 "external links are not checked" "[Steam](https://store.steampowered.com/) ![Badge](https://img.shields.io/x)"
expect 1 "a link to a missing page" "[Gone]($wiki/Gone-page)"
expect 1 "a missing image" "![Shot](images/S02.png)"
expect 1 "a link to a missing page with an anchor" "[Gone]($wiki/Gone-page#x)"

if [ "$failures" -gt 0 ]; then
  echo "$failures test(s) failed"
  exit 1
fi
