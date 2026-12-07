#!/usr/bin/env bash
# Tests scripts/ci/scheduled-watchdog.sh against a fake gh that records its calls.
# Run: scripts/tests/scheduled-watchdog.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/scheduled-watchdog.sh"
root="$(mktemp -d)"
trap 'rm -rf "$root"' EXIT
failures=0

# The fake gh prints what the real --jq would print: $FAKE_COUNT for "api" (scheduled runs in the window) and
# $FAKE_OPEN_ISSUE for "issue list". It logs every call.
mkdir -p "$root/bin"
cat > "$root/bin/gh" <<'FAKE'
#!/usr/bin/env bash
echo "$*" >> "$FAKE_LOG"
case "$1 ${2:-}" in
  api*) echo "${FAKE_COUNT:-0}" ;;
  "issue list") echo "${FAKE_OPEN_ISSUE:-}" ;;
esac
FAKE
chmod +x "$root/bin/gh"

# 2026-12-07T12:00:00Z
now=1796644800

run() {
  : > "$root/log"
  PATH="$root/bin:$PATH" FAKE_LOG="$root/log" FAKE_COUNT="$1" FAKE_OPEN_ISSUE="$2" WATCHDOG_NOW="$now" \
    GITHUB_REPOSITORY=o/r RUN_URL=https://run "$script" nightly.yml "Nightly (scheduled)" 48 > /dev/null
}

expect() {
  local name="$1" pattern="$2"
  if grep -qE -- "$pattern" "$root/log"; then
    echo "ok   $name"
  else
    echo "FAIL $name: no '$pattern' call in:"; cat "$root/log"
    failures=$((failures + 1))
  fi
}

refuse() {
  local name="$1" pattern="$2"
  if grep -qE -- "$pattern" "$root/log"; then
    echo "FAIL $name: unexpected '$pattern' call in:"; cat "$root/log"
    failures=$((failures + 1))
  else
    echo "ok   $name"
  fi
}

run 0 ""
expect "asks only for runs of the last 48 hours" "actions/workflows/nightly.yml/runs\?event=workflow_dispatch&created=>=2026-12-05T12:00:00Z"
expect "no scheduled run and no open issue opens one" "issue create --repo o/r --title Nightly \(scheduled\): no run for 48 hours"

run 0 "12"
refuse "no scheduled run with an open issue leaves it alone" "issue (create|comment|close)"

run 1 "12"
expect "a scheduled run with an open issue closes it" "issue close 12 --repo o/r"

run 2 ""
refuse "a scheduled run without an open issue changes nothing" "issue (create|comment|close)"

[ "$failures" -eq 0 ] || exit 1
