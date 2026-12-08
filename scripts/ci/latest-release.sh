#!/usr/bin/env bash
# Prints "<tag> <published_at>" of the newest published release of any kind (stable, release candidate or developer
# build; ADR 0013), or nothing when there is none. The scheduled runs (nightly.yml, health.yml) test this release:
# its commit and, in the nightly run, its downloaded files.
# With --no-dev, developer builds (vX.Y.Z-dev.N) are left out: the newest stable release or release candidate, which
# Health's CodeQL release scan compares with main (the nightly run publishes a developer build of every new main, so
# the newest release of any kind is nearly always main itself).
# With --no-rc, release candidates are left out: the newest release the Developer channel offers (a developer build or
# stable release), which the nightly run compares main's app files with to decide whether to publish (app-changed.sh).
#
#   scripts/ci/latest-release.sh [--no-dev | --no-rc]
#
# Needs GH_TOKEN and GITHUB_REPOSITORY.
set -euo pipefail
: "${GITHUB_REPOSITORY:?}"

leave_out=""
case "${1:-}" in
  "") ;;
  --no-dev) leave_out=dev ;;
  --no-rc) leave_out=rc ;;
  *) echo "usage: $0 [--no-dev | --no-rc]" >&2; exit 2 ;;
esac

# Developer build tags end in -dev.N, release candidate tags in -rc.N; the chosen kind is filtered out.
filter='[.[] | select((.draft | not) and .published_at != null)]'
if [ -n "$leave_out" ]; then filter="$filter"' | map(select(.tag_name | test("-'"$leave_out"'\\.[0-9]+$") | not))'; fi

gh api "repos/$GITHUB_REPOSITORY/releases?per_page=100" \
  --jq "$filter"' | sort_by(.published_at) | last // empty | "\(.tag_name) \(.published_at)"'
