#!/usr/bin/env bash
# Prints the release notes (Markdown) of the release <tag> about to be published from <commit> (release.yml,
# nightly.yml; Jerzy, 2026-12-11). The notes are incremental per kind of release: they cover the commits since the tag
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
# On top goes a "Summary": QMM_RELEASE_DESCRIPTION when it is set (the Release workflow's input "Release description",
# written by hand), else three or four sentences written by AI when GitHub Models answers (free, with the workflow's
# token and the permission models: read). Any failure of GitHub Models (no permission, rate limit, timeout, empty
# answer) only drops the summary, with a warning that says why: the notes, and so the release, never depend on it.
#
# Needs GH_TOKEN and GITHUB_REPOSITORY. QMM_NOTES_SUMMARY=off leaves the AI summary out.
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
titles=""
while read -r sha subject; do
  [ -z "$sha" ] && continue
  app="$(git diff-tree --root --no-commit-id --name-only -r "$sha" | "$here/app-changed.sh")"
  [ "$app" = "app=true" ] || continue
  pr="$(gh api "repos/$GITHUB_REPOSITORY/commits/$sha/pulls" \
    --jq '[.[] | select(.merged_at != null)][0] // empty | "\(.title)\t@\(.user.login)\t\(.html_url)"' 2>/dev/null || true)"
  if [ -n "$pr" ]; then
    IFS=$'\t' read -r title login url <<< "$pr"
    lines+="* $title by $login in $url"$'\n'
  else
    title="$subject"
    lines+="* $subject"$'\n'
  fi
  titles+="- $title"$'\n'
done <<< "$history"

if [ -n "$lines" ]; then
  changes="## What's Changed"$'\n'"$lines"
else
  changes="## What's Changed"$'\n'"No changes to the app itself${base:+ since $base}."$'\n'
fi
changes+=$'\n'"**Full Changelog**: $full_changelog"

summary=""
summary_note=""
if [ -n "${QMM_RELEASE_DESCRIPTION:-}" ]; then
  summary="$QMM_RELEASE_DESCRIPTION"
elif [ "${QMM_NOTES_SUMMARY:-on}" != off ] && [ -n "$titles" ]; then
  prompt="These are the changes in release $tag of QMM (Quasimorph Mod Manager), a desktop app that installs and \
updates mods for the game Quasimorph, one pull request title per line. Write a summary of three or four sentences for \
its users: what is new or fixed for them, in plain prose, without lists, headings, links, version numbers or names of \
people. Don't mention anything that isn't in the list.

$titles"
  request="$(jq -n --arg prompt "$prompt" \
    '{model: "openai/gpt-4.1-mini", temperature: 0.2, max_tokens: 300, messages: [{role: "user", content: $prompt}]}')"
  response="$(mktemp)"
  curl_error="$(mktemp)"
  status="$(curl -sS --max-time 90 -o "$response" -w '%{http_code}' https://models.github.ai/inference/chat/completions \
      -H "Authorization: Bearer $GH_TOKEN" -H "Content-Type: application/json" -d "$request" 2>"$curl_error" || true)"
  if [ "$status" = 200 ]; then
    summary="$(jq -r '.choices[0].message.content // empty' "$response" 2>/dev/null || true)"
  fi
  if [ -n "$summary" ]; then
    summary_note="_Summary written by AI (GitHub Models) from the list below._"
  else
    # The error body names the reason (for example the rate limit); it holds no secret.
    reason="$(cat "$curl_error" "$response" | head -c 300 | tr '\n' ' ')"
    echo "::warning::No AI summary for $tag: GitHub Models answered HTTP $status: $reason; notes without it" >&2
  fi
  rm -f "$response" "$curl_error"
fi

if [ -n "$summary" ]; then
  printf '## Summary\n\n%s\n\n' "$summary"
  if [ -n "$summary_note" ]; then printf '%s\n\n' "$summary_note"; fi
fi
printf '%s\n' "$changes"
