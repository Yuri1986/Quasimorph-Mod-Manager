#!/usr/bin/env bash
# Prints the release notes (Markdown) of the release <tag> about to be published from <commit> (release.yml,
# nightly.yml; maintainer, 2026-12-11). The notes are incremental per kind of release: they cover the commits since the tag
# scripts/ci/versions.sh notes-base picks (the previous release of the same kind and version, else the newest stable
# release below the version), or since the start of the project when there is none. GitHub's own --generate-notes
# can't do this: it always compares with the newest older release of any kind.
# "What's Changed" lists only the pull requests (or commits without one) that changed what QMM ships, by the same
# allowlist that decides whether the nightly run publishes a developer build (scripts/ci/app-changed.sh): changes to
# tests, CI, docs and other infrastructure are left out of every kind of release.
#
#   scripts/ci/release-notes.sh <tag> <commit> > notes.md
#
# Needs the git history of <commit> and the base tag (actions/checkout fetch-depth: 0).
# On top goes a "Summary" when QMM_RELEASE_DESCRIPTION is set (the Release workflow's input "Release description",
# written by hand). There is no AI summary: GitHub Models, the only free route, was retired on 2026-07-30.
#
# Needs GH_TOKEN and GITHUB_REPOSITORY.
set -euo pipefail
: "${GITHUB_REPOSITORY:?}"

tag="${1:?tag}"
commit="${2:?commit}"
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo_url="https://github.com/$GITHUB_REPOSITORY"

base="$(gh api "repos/$GITHUB_REPOSITORY/releases?per_page=100" \
  --jq '.[] | select(.draft | not) | .tag_name' | "$here/versions.sh" notes-base "$tag")"

if [ -n "$base" ]; then
  echo "Release notes of $tag: app changes since $base" >&2
  history="$(git log --first-parent --format='%H %s' "$base..$commit")"
  full_changelog="$repo_url/compare/$base...$tag"
else
  echo "Release notes of $tag: no earlier release to compare with, app changes since the start of the project" >&2
  history="$(git log --first-parent --format='%H %s' "$commit")"
  full_changelog="$repo_url/commits/$tag"
fi

lines=""
while read -r sha subject; do
  [ -z "$sha" ] && continue
  # The first commit of the project has no parent; it is compared with the empty tree.
  parent="$(git rev-parse --quiet --verify "$sha^" || git hash-object -t tree /dev/null)"
  app="$(git diff-tree --root --no-commit-id --name-only -r "$sha" | "$here/app-changed.sh" "$parent" "$sha")"
  [ "$app" = "app=true" ] || continue
  pr="$(gh api "repos/$GITHUB_REPOSITORY/commits/$sha/pulls" \
    --jq '[.[] | select(.merged_at != null)][0] // empty | "\(.title)\t@\(.user.login)\t\(.html_url)"' 2>/dev/null || true)"
  if [ -n "$pr" ]; then
    IFS=$'\t' read -r title login url <<< "$pr"
    lines+="* $title by $login in $url"$'\n'
  else
    lines+="* $subject"$'\n'
  fi
done <<< "$history"

if [ -n "$lines" ]; then
  changes="## What's Changed"$'\n'"$lines"
else
  changes="## What's Changed"$'\n'"No changes to the app itself${base:+ since $base}."$'\n'
fi
changes+=$'\n'"**Full Changelog**: $full_changelog"

summary="${QMM_RELEASE_DESCRIPTION:-}"
if [ -n "$summary" ]; then printf '## Summary\n\n%s\n\n' "$summary"; fi
printf '%s\n' "$changes"
