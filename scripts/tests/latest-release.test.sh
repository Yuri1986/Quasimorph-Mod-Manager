#!/usr/bin/env bash
# Tests scripts/ci/latest-release.sh with a stand-in for gh that answers from the release list below.
# Run: scripts/tests/latest-release.test.sh (needs jq)
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/latest-release.sh"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
failures=0

# gh api <path> --jq <filter>: applies the filter to $RELEASES_JSON, as gh would to the API's answer.
mkdir "$work/bin"
cat > "$work/bin/gh" <<'GH'
#!/usr/bin/env bash
set -euo pipefail
filter=""
while [ $# -gt 0 ]; do
  case "$1" in --jq) filter="$2"; shift 2 ;; *) shift ;; esac
done
printf '%s' "$RELEASES_JSON" | jq -r "$filter"
GH
chmod +x "$work/bin/gh"

release() { printf '{"tag_name":"%s","published_at":%s,"draft":%s}' "$1" "$2" "$3"; }

check() {
  local name="$1" json="$2" expected="$3" actual
  shift 3
  actual="$(RELEASES_JSON="$json" GITHUB_REPOSITORY=owner/repo PATH="$work/bin:$PATH" "$script" "$@" | cut -d' ' -f1)"
  if [ "$actual" = "$expected" ]; then
    echo "ok   $name"
  else
    echo "FAIL $name: expected '$expected', got '$actual'"
    failures=$((failures + 1))
  fi
}

# The day the nightly gate is about: dev.5 published at night, tested, its fixes released as rc.1 the same day.
day="[$(release v1.0.0-dev.5 '"2026-12-10T02:40:00Z"' false),$(release v1.0.0-rc.1 '"2026-12-10T16:00:00Z"' false),$(release v1.0.0-dev.4 '"2026-12-09T02:40:00Z"' false)]"
check "a release candidate after the newest developer build is the newest release" "$day" v1.0.0-rc.1
check "--no-dev: the newest release candidate" "$day" v1.0.0-rc.1 --no-dev

stable="[$(release v1.0.0-rc.1 '"2026-12-10T16:00:00Z"' false),$(release v1.0.0 '"2026-12-11T10:00:00Z"' false),$(release v1.0.1-dev.1 '"2026-12-12T02:40:00Z"' false)]"
check "a developer build after a stable release is the newest release" "$stable" v1.0.1-dev.1
check "--no-dev: the stable release" "$stable" v1.0.0 --no-dev

drafts="[$(release v1.0.0-dev.5 '"2026-12-10T02:40:00Z"' false),$(release v1.0.0-rc.1 null true),$(release v1.0.0-rc.2 '"2026-12-11T09:00:00Z"' true)]"
check "drafts and unpublished releases don't count" "$drafts" v1.0.0-dev.5
check "no releases: nothing" "[]" ""

[ "$failures" -eq 0 ] || exit 1
