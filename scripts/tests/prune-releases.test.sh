#!/usr/bin/env bash
# Tests scripts/ci/prune-releases.sh against a fake gh that records its calls. Run: scripts/tests/prune-releases.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/prune-releases.sh"
root="$(mktemp -d)"
trap 'rm -rf "$root"' EXIT
failures=0

# The fake gh answers the two listings with what the real --jq would print, fails deleting $FAKE_PROTECTED, and logs
# every call.
mkdir -p "$root/bin"
cat > "$root/bin/gh" <<'FAKE'
#!/usr/bin/env bash
echo "$*" >> "$FAKE_LOG"
case "$*" in
  *matching-refs/tags/v*) printf '%s\n' v1.0.0 v1.0.1-rc.1 v1.0.1-rc.2 v1.0.1-dev.3 v1.0.1-dev.4 ;;
  *"/releases?per_page=100"*) printf '%s\n' v1.0.0 v1.0.1-rc.1 v1.0.1-rc.2 v1.0.1-dev.4 ;;
  *"-X DELETE"*"$FAKE_PROTECTED"*) exit 1 ;;
esac
FAKE
chmod +x "$root/bin/gh"

run() {
  PATH="$root/bin:$PATH" FAKE_LOG="$root/log" FAKE_PROTECTED="${2:-none}" GITHUB_REPOSITORY=o/r "$script" "$1"
}

check() {
  local name="$1" expected="$2"
  if grep -qF -- "$expected" "$root/log"; then
    echo "ok   $name"
  else
    echo "FAIL $name: no '$expected' call in:"; cat "$root/log"
    failures=$((failures + 1))
  fi
}

check_not() {
  local name="$1" unexpected="$2"
  if grep -qF -- "$unexpected" "$root/log"; then
    echo "FAIL $name: unexpected '$unexpected' call in:"; cat "$root/log"
    failures=$((failures + 1))
  else
    echo "ok   $name"
  fi
}

: > "$root/log"
run v1.0.1-dev.4 > /dev/null
check_not "dev: deletes nothing" "DELETE"
check_not "dev: deletes no release" "release delete"

: > "$root/log"
run v1.0.1-rc.2 > /dev/null
check_not "rc: deletes nothing" "DELETE"

: > "$root/log"
output=$(run v1.0.1 v1.0.1-rc.1)
check "stable: every pre-release below it goes" "release delete v1.0.1-dev.4 --repo o/r --yes"
check "stable: tags without a release go too" "api -X DELETE repos/o/r/git/refs/tags/v1.0.1-dev.3"
check_not "stable: older stable releases stay" "v1.0.0"
if printf '%s' "$output" | grep -q "::warning::Couldn't delete the tag v1.0.1-rc.1"; then
  echo "ok   a protected tag is a warning"
else
  echo "FAIL a protected tag is a warning: $output"
  failures=$((failures + 1))
fi

[ "$failures" -eq 0 ] || exit 1
