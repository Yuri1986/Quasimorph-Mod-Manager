#!/usr/bin/env bash
# Tests the decision of scripts/ci/github-rate-limit.sh. Run: scripts/tests/github-rate-limit.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/github-rate-limit.sh"
failures=0

check() {
  local name="$1" remaining="$2" reset="$3" now="$4" expected="$5" actual
  actual="$("$script" decide "$remaining" "$reset" "$now")"
  if [ "$actual" = "$expected" ]; then
    echo "ok   $name"
  else
    echo "FAIL $name: expected '$expected', got '$actual'"
    failures=$((failures + 1))
  fi
}

check "plenty left: run" 60 2000 1000 run
check "exactly the calls needed: run" 10 2000 1000 run
check "too few left, reset soon: wait for it" 3 1300 1000 "wait 305"
check "too few left, reset at the wait limit: wait" 0 1595 1000 "wait 600"
check "too few left, reset far away: skip" 0 4600 1000 skip
check "too few left, reset already passed: run" 0 990 1000 run

[ "$failures" -eq 0 ] || exit 1
