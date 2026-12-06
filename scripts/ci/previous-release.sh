#!/usr/bin/env bash
# Prints the tag of the release an existing user would update from to <tag> (plan 131, ADR 0013, post-release
# verification): the newest older release of the same kind (scripts/ci/versions.sh kind), because an installed copy
# with the default setting uses its own kind's channel: a stable copy is offered the next stable release, a release
# candidate the next candidate, a developer build the next developer build. Prints nothing when there is none (the
# first release of its kind, or the older ones were pruned).
#
#   gh api "repos/<owner>/<repo>/releases" --jq '.[] | select(.draft | not) | "\(.tag_name) \(.prerelease)"' \
#     | scripts/ci/previous-release.sh <tag>
#
# stdin: one "<tag> <true|false>" line per published release, newest first (the order GitHub's API returns); the
# second field is ignored.
set -euo pipefail

versions="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/versions.sh"
tag="$1"
want="$("$versions" kind "$tag" 2>/dev/null || echo other)"

seen=false
while read -r name _; do
  [ -z "$name" ] && continue
  if [ "$seen" = false ]; then
    [ "$name" = "$tag" ] && seen=true
    continue
  fi
  if [ "$want" != other ] && [ "$("$versions" kind "$name" 2>/dev/null || echo other)" = "$want" ]; then
    echo "$name"
    exit 0
  fi
done
