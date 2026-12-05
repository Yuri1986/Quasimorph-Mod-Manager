#!/usr/bin/env bash
# Prints the tag of the release an existing user would update from to <tag> (plan 131, post-release verification):
# for a pre-release tag (one with a "-", such as v1.1.0-rc.2) the newest older pre-release, because a release
# candidate copy is always offered the next one; for a stable tag the newest older stable release, because a stable
# copy doesn't see pre-releases by default. Prints nothing when there is none (the first release of its kind).
#
#   gh api "repos/<owner>/<repo>/releases" --jq '.[] | select(.draft | not) | "\(.tag_name) \(.prerelease)"' \
#     | scripts/ci/previous-release.sh <tag>
#
# stdin: one "<tag> <true|false>" line per published release, newest first (the order GitHub's API returns).
set -euo pipefail

tag="$1"
case "$tag" in *-*) want=true ;; *) want=false ;; esac

seen=false
while read -r name prerelease; do
  [ -z "$name" ] && continue
  if [ "$seen" = false ]; then
    [ "$name" = "$tag" ] && seen=true
    continue
  fi
  if [ "$prerelease" = "$want" ]; then
    echo "$name"
    exit 0
  fi
done
