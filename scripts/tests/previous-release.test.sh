#!/usr/bin/env bash
# Tests scripts/ci/previous-release.sh. Run: scripts/tests/previous-release.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/previous-release.sh"
failures=0
releases="v1.1.1-dev.2 true
v1.1.0 false
v1.1.0-rc.2 true
v1.1.0-dev.7 true
v1.1.0-rc.1 true
v1.1.0-dev.5 true
v1.0.0 false
v1.0.0-rc.1 true"

check() {
  local name="$1" tag="$2" expected="$3" actual
  actual="$(printf '%s\n' "$releases" | "$script" "$tag")"
  if [ "$actual" = "$expected" ]; then
    echo "ok   $name"
  else
    echo "FAIL $name: expected '$expected', got '$actual'"
    failures=$((failures + 1))
  fi
}

check "stable tag: newest older stable" v1.1.0 v1.0.0
check "release candidate: newest older candidate, never a dev build" v1.1.0-rc.2 v1.1.0-rc.1
check "first candidate of a line: the previous line's candidate" v1.1.0-rc.1 v1.0.0-rc.1
check "developer build: newest older developer build" v1.1.1-dev.2 v1.1.0-dev.7
check "first developer build: nothing" v1.1.0-dev.5 ""
check "first stable: nothing" v1.0.0 ""
check "first pre-release: nothing" v1.0.0-rc.1 ""
check "unknown tag: nothing" v9.9.9 ""

[ "$failures" -eq 0 ] || exit 1
