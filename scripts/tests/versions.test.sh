#!/usr/bin/env bash
# Tests scripts/ci/versions.sh. Run: scripts/tests/versions.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/versions.sh"
failures=0

check() {
  local name="$1" expected="$2" actual="$3"
  if [ "$actual" = "$expected" ]; then
    echo "ok   $name"
  else
    echo "FAIL $name: expected '$expected', got '$actual'"
    failures=$((failures + 1))
  fi
}

kind() { "$script" kind "$1" 2>/dev/null || echo "none"; }
check "kind: stable" stable "$(kind v1.2.3)"
check "kind: rc" rc "$(kind 1.2.3-rc.4)"
check "kind: dev" dev "$(kind v1.2.3-dev.10)"
check "kind: other suffix" none "$(kind v1.2.3-beta.1)"
check "kind: dry run" none "$(kind 0.0.1-dryrun.5)"
check "kind: not a version" none "$(kind latest)"

next() { printf '%s\n' "$1" | "$script" next-dev ${2:+"$2"}; }
check "next-dev: nothing yet" "0.0.1-dev.1" "$(next "")"
check "next-dev: open RC, no stable" "1.0.0-dev.1" "$(next "v1.0.0-rc.1
v1.0.0-rc.2")"
check "next-dev: continues the number" "1.0.0-dev.4" "$(next "v1.0.0-rc.2
v1.0.0-dev.3")"
check "next-dev: after a stable, patch + 1" "1.0.1-dev.1" "$(next "v1.0.0
v1.0.0-dev.9
v0.9.0")"
check "next-dev: old RC below the stable is ignored" "1.0.1-dev.1" "$(next "v1.0.0
v1.0.0-rc.3")"
check "next-dev: RC of the next minor" "1.1.0-dev.1" "$(next "v1.0.0
v1.0.1-dev.5
v1.1.0-rc.1")"
check "next-dev: next version input" "1.1.0-dev.1" "$(next "v1.0.0
v1.0.1-dev.5" 1.1.0)"
check "next-dev: next version already released is ignored" "1.0.1-dev.6" "$(next "v1.0.0
v1.0.1-dev.5" 1.0.0)"
check "next-dev: never below an earlier developer build" "1.0.0-dev.2" "$(next "v1.0.0-dev.1")"
check "next-dev: numeric version order" "1.10.1-dev.1" "$(next "v1.9.0
v1.10.0")"
check "next-dev: bad next version fails" "failed" "$(next "v1.0.0" 1.1 2>/dev/null || echo failed)"

release() { printf '%s\n' "$1" | "$script" next-release "$2" "$3" 2>/dev/null || echo failed; }
rtags="v1.0.0
v1.0.1-dev.1
v1.1.0-rc.1
v1.1.0-rc.2
v1.1.0-rc.10
v1.1.0-dev.3"
check "next-release: stable is X.Y.Z" "1.1.0" "$(release "$rtags" 1.1.0 stable)"
check "next-release: next rc counts up (numeric)" "1.1.0-rc.11" "$(release "$rtags" 1.1.0 rc)"
check "next-release: dev builds aren't counted for rc" "1.0.1-rc.1" "$(release "$rtags" 1.0.1 rc)"
check "next-release: first rc of a version" "1.0.1-rc.1" "$(release "$rtags" 1.0.1 rc)"
check "next-release: other versions' numbers don't count" "1.2.0-rc.1" "$(release "$rtags" 1.2.0 rc)"
check "next-release: nothing released yet" "1.0.0-rc.1" "$(release "" 1.0.0 rc)"
check "next-release: leading v allowed" "1.1.0-rc.11" "$(release "$rtags" v1.1.0 rc)"
check "next-release: stable already exists" "failed" "$(release "$rtags" 1.0.0 stable)"
check "next-release: rc after its stable" "failed" "$(release "$rtags" 1.0.0 rc)"
check "next-release: dev is the nightly's" "failed" "$(release "$rtags" 1.1.0 dev)"
check "next-release: below the newest stable" "failed" "$(release "$rtags" 0.9.0 rc)"
check "next-release: stable below the newest stable" "failed" "$(release "$rtags" 0.9.5 stable)"
check "next-release: suffix typed" "failed" "$(release "$rtags" 1.1.0-rc.3 rc)"
check "next-release: not X.Y.Z" "failed" "$(release "$rtags" 1.1 rc)"
check "next-release: unknown kind" "failed" "$(release "$rtags" 1.1.0 beta)"

prune() { printf '%s\n' "$2" | "$script" prune "$1" | tr '\n' ' ' | sed 's/ $//'; }
tags="v1.0.0
v1.0.1-rc.1
v1.0.1-rc.2
v1.0.1-dev.3
v1.0.1-dev.4
v1.1.0-dev.1
v1.0.1-beta.1"
check "prune: a dev build keeps the history" "" "$(prune v1.0.1-dev.4 "$tags")"
check "prune: a candidate keeps the history" "" "$(prune v1.0.1-rc.2 "$tags")"
check "prune: stable drops everything below it" "v1.0.1-rc.1 v1.0.1-rc.2 v1.0.1-dev.3 v1.0.1-dev.4" "$(prune v1.0.1 "$tags
v1.0.1")"
check "prune: never a stable tag" "" "$(prune v1.0.0 "v0.9.0
v1.0.0")"
check "prune: refuses other tags" "failed" "$(printf 'v1\n' | "$script" prune v1.0.1-beta.1 2>/dev/null || echo failed)"

tags="v1.1.0-rc.2
v1.1.0-dev.7
v1.1.0-rc.1
v1.1.0-dev.5
v1.0.1
v1.0.0
v1.0.0-rc.1
v1.0.0-dev.5
v1.0.0-dev.4
v0.9.0"
base() { printf '%s\n' "$tags" | "$script" notes-base "$1"; }
check "notes-base: rc from the previous rc of its version" "v1.1.0-rc.1" "$(base v1.1.0-rc.2)"
check "notes-base: dev from the previous dev of its version" "v1.1.0-dev.5" "$(base v1.1.0-dev.6)"
check "notes-base: never another kind" "v1.1.0-rc.2" "$(base v1.1.0-rc.3)"
check "notes-base: first rc of a version from the stable below" "v1.0.1" "$(base v1.2.0-rc.1)"
check "notes-base: first dev of a version from the stable below" "v1.0.1" "$(base v1.0.2-dev.1)"
check "notes-base: stable from the previous stable" "v1.0.1" "$(base v1.1.0)"
check "notes-base: lower numbers only" "v1.0.0-dev.4" "$(base v1.0.0-dev.5)"
check "notes-base: first stable from the stable below" "v0.9.0" "$(base v1.0.0)"
check "notes-base: no stable yet: from the start" "" "$(printf '%s\n' "v1.0.0-dev.5" | "$script" notes-base v1.0.0-rc.1)"
check "notes-base: first stable, nothing earlier" "" "$(printf '%s\n' "v1.0.0-rc.1" | "$script" notes-base v1.0.0)"

[ "$failures" -eq 0 ] || exit 1
