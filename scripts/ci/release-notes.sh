#!/usr/bin/env bash
# Prints the release notes (Markdown) of the release <tag> about to be published from <commit> (release.yml,
# nightly.yml; Jerzy, 2026-12-11). The notes are incremental per kind of release: they list the pull requests merged
# since the tag scripts/ci/versions.sh notes-base picks (the previous release of the same kind and version, else the
# newest stable release below the version), or since the start of the project when there is none. GitHub's own
# --generate-notes can't do this: it always compares with the newest older release of any kind.
#
#   scripts/ci/release-notes.sh <tag> <commit> > notes.md
#
# With a base tag the list comes from GitHub's generate-notes API (same format as before); without one it is built
# from the git history of <commit>, which therefore needs a full clone (actions/checkout fetch-depth: 0).
# A short summary written by AI is put on top when GitHub Models answers (free, with the workflow's token and the
# permission models: read). Any failure there (no permission, rate limit, timeout, empty answer) only drops the
# summary: the notes, and so the release, never depend on it.
#
# Needs GH_TOKEN and GITHUB_REPOSITORY. QMM_NOTES_SUMMARY=off leaves the summary out.
set -euo pipefail
: "${GITHUB_REPOSITORY:?}"

tag="${1:?tag}"
commit="${2:?commit}"
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo_url="https://github.com/$GITHUB_REPOSITORY"

base="$(gh api "repos/$GITHUB_REPOSITORY/releases?per_page=100" \
  --jq '.[] | select(.draft | not) | .tag_name' | "$here/versions.sh" notes-base "$tag")"

if [ -n "$base" ]; then
  echo "Release notes of $tag: changes since $base" >&2
  changes="$(gh api -X POST "repos/$GITHUB_REPOSITORY/releases/generate-notes" \
    -f tag_name="$tag" -f target_commitish="$commit" -f previous_tag_name="$base" --jq .body)"
else
  echo "Release notes of $tag: no earlier release to compare with, changes since the start of the project" >&2
  history="$(git log --first-parent --format='%H %s' "$commit")"
  lines=""
  while read -r sha subject; do
    [ -z "$sha" ] && continue
    pr="$(gh api "repos/$GITHUB_REPOSITORY/commits/$sha/pulls" \
      --jq '[.[] | select(.merged_at != null)][0] // empty | "\(.title) by @\(.user.login) in \(.html_url)"' 2>/dev/null || true)"
    lines+="* ${pr:-$subject}"$'\n'
  done <<< "$history"
  changes="## What's Changed"$'\n'"$lines"$'\n'"**Full Changelog**: $repo_url/commits/$tag"
fi

summary=""
if [ "${QMM_NOTES_SUMMARY:-on}" != off ]; then
  prompt="These are the changes in release $tag of QMM (Quasimorph Mod Manager), a desktop app that installs and \
updates mods for the game Quasimorph. Write a summary of three or four sentences for its users: what is new or fixed \
for them, in plain prose, without lists, headings, links, version numbers or names of people. Leave out changes that \
only concern the build, tests or CI unless nothing else changed. Don't mention anything that isn't in the list.

$changes"
  request="$(jq -n --arg prompt "$prompt" \
    '{model: "openai/gpt-4.1-mini", temperature: 0.2, max_tokens: 300, messages: [{role: "user", content: $prompt}]}')"
  summary="$(curl -sS --fail --max-time 60 https://models.github.ai/inference/chat/completions \
      -H "Authorization: Bearer $GH_TOKEN" -H "Content-Type: application/json" -d "$request" 2>/dev/null \
    | jq -r '.choices[0].message.content // empty' 2>/dev/null || true)"
  if [ -z "$summary" ]; then echo "::warning::No AI summary for $tag (GitHub Models didn't answer); notes without it" >&2; fi
fi

if [ -n "$summary" ]; then
  printf '## Summary\n\n%s\n\n_Summary written by AI (GitHub Models) from the list below._\n\n' "$summary"
fi
printf '%s\n' "$changes"
