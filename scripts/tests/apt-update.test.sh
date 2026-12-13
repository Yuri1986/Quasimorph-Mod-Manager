#!/usr/bin/env bash
# Tests scripts/ci/apt-update.sh. Run: scripts/tests/apt-update.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/apt-update.sh"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
failures=0

pass() { echo "ok   $1"; }
fail() { echo "FAIL $1"; failures=$((failures + 1)); }

# A fake apt-get that fails its first $FAIL_TIMES calls and counts them in $work/calls.
cat > "$work/apt-get" <<'FAKE'
#!/usr/bin/env bash
calls="$(cat "$WORK/calls" 2>/dev/null || echo 0)"
calls=$((calls + 1))
echo "$calls" > "$WORK/calls"
[ "$calls" -gt "$FAIL_TIMES" ]
FAKE
chmod +x "$work/apt-get"

run() {
  local fail_times="$1"
  rm -f "$work/calls"
  WORK="$work" FAIL_TIMES="$fail_times" APT_GET="$work/apt-get" APT_SOURCES_DIR="$work/sources" APT_RETRY_DELAY=0 \
    "$script" > "$work/out" 2>&1
}

mkdir -p "$work/sources"
echo "deb [arch=amd64] https://packages.microsoft.com/ubuntu/26.04/prod resolute main" > "$work/sources/microsoft-prod.list"
printf 'Types: deb\nURIs: https://packages.microsoft.com/repos/azure-cli/\n' > "$work/sources/azure-cli.sources"
printf 'Types: deb\nURIs: http://archive.ubuntu.com/ubuntu/\n' > "$work/sources/ubuntu.sources"

if run 0; then pass "succeeds when the update works"; else fail "succeeds when the update works"; fi
if [ -f "$work/sources/microsoft-prod.list.disabled" ] && [ ! -e "$work/sources/microsoft-prod.list" ]; then
  pass "disables Microsoft's .list source"
else
  fail "disables Microsoft's .list source"
fi
if [ -f "$work/sources/azure-cli.sources.disabled" ]; then pass "disables a .sources file naming Microsoft"; else fail "disables a .sources file naming Microsoft"; fi
if [ -f "$work/sources/ubuntu.sources" ]; then pass "keeps Ubuntu's own source"; else fail "keeps Ubuntu's own source"; fi
if [ "$(cat "$work/calls")" = 1 ]; then pass "updates once when it works"; else fail "updates once when it works"; fi

if run 0 && [ -f "$work/sources/microsoft-prod.list.disabled" ] && [ ! -e "$work/sources/microsoft-prod.list.disabled.disabled" ]; then
  pass "a second run leaves disabled sources alone"
else
  fail "a second run leaves disabled sources alone"
fi

if run 2 && [ "$(cat "$work/calls")" = 3 ]; then pass "retries until the third try works"; else fail "retries until the third try works"; fi
if grep -q '::warning::apt-get update failed (attempt 1 of 3)' "$work/out"; then pass "warns about a failed try"; else fail "warns about a failed try"; fi

if ! run 3 && [ "$(cat "$work/calls")" = 3 ]; then pass "fails after 3 failed tries"; else fail "fails after 3 failed tries"; fi
if grep -q '::error::apt-get update failed 3 times' "$work/out"; then pass "reports the failure"; else fail "reports the failure"; fi

rm -rf "$work/sources"
if run 0; then pass "works without a sources folder"; else fail "works without a sources folder"; fi

[ "$failures" -eq 0 ] || exit 1
