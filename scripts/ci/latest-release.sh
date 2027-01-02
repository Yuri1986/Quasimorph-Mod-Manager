#!/usr/bin/env bash
# Prints "<tag> <published_at>" of the newest published release of any kind (stable, release candidate or developer
# build; ADR 0013), or nothing when there is none. The scheduled runs (nightly.yml, health.yml) test this release:
# its commit and, in the nightly run, its downloaded files.
# The nightly run also compares main's app files with this release to decide whether to publish a developer build
# (app-changed.sh): a release candidate or stable release counts, so no developer build follows one that already has
# main's app (maintainer, 2026-12-11).
#
#   scripts/ci/latest-release.sh
#
# Needs GH_TOKEN and GITHUB_REPOSITORY.
set -euo pipefail
: "${GITHUB_REPOSITORY:?}"

gh api "repos/$GITHUB_REPOSITORY/releases?per_page=100" \
  --jq '[.[] | select((.draft | not) and .published_at != null)] | sort_by(.published_at) | last // empty | "\(.tag_name) \(.published_at)"'
