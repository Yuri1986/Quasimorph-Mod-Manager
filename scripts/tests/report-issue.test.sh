#!/usr/bin/env bash
# Tests scripts/ci/report-issue.sh against a fake gh that records its calls. Run: scripts/tests/report-issue.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/report-issue.sh"
root="$(mktemp -d)"
trap 'rm -rf "$root"' EXIT
failures=0

# The fake gh prints $FAKE_OPEN_ISSUE for "issue list" (what the real --jq would print) and logs every call.
mkdir -p "$root/bin"
cat > "$root/bin/gh" <<'FAKE'
#!/usr/bin/env bash
echo "$*" >> "$FAKE_LOG"
if [ "$1 $2" = "issue list" ]; then echo "${FAKE_OPEN_ISSUE:-}"; fi
FAKE
chmod +x "$root/bin/gh"

run() {
  local name="$1" open="$2" status="$3" expected="$4"
  : > "$root/log"
  PATH="$root/bin:$PATH" FAKE_LOG="$root/log" FAKE_OPEN_ISSUE="$open" GITHUB_REPOSITORY=o/r RUN_URL=https://run \
    "$script" "$status" "Nightly run failed" "details" > /dev/null
  if grep -q -- "$expected" "$root/log"; then
    echo "ok   $name"
  else
    echo "FAIL $name: no '$expected' call in:"; cat "$root/log"
    failures=$((failures + 1))
  fi
}

run "failure without an open issue opens one" "" failure "issue create --repo o/r --title Nightly run failed"
run "failure with an open issue comments on it" "12" failure "issue comment 12 --repo o/r"
run "success with an open issue closes it" "12" success "issue close 12 --repo o/r"

: > "$root/log"
PATH="$root/bin:$PATH" FAKE_LOG="$root/log" FAKE_OPEN_ISSUE="" GITHUB_REPOSITORY=o/r RUN_URL=https://run \
  "$script" success "Nightly run failed" "details" > /dev/null
if grep -qE "issue (create|comment|close)" "$root/log"; then
  echo "FAIL success without an open issue changes nothing"; failures=$((failures + 1))
else
  echo "ok   success without an open issue changes nothing"
fi

[ "$failures" -eq 0 ] || exit 1
