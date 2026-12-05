#!/usr/bin/env bash
# Keeps one GitHub issue per scheduled check (plan 131): on failure it opens the issue, or comments on the open one;
# on success it closes the open one. Matches the issue by its exact title, so every check passes its own title.
#
#   scripts/ci/report-issue.sh <failure|success> <title> <body>
#
# Needs GH_TOKEN (the job's github.token with issues: write), GITHUB_REPOSITORY and RUN_URL.
set -euo pipefail

status="$1" title="$2" body="$3"
: "${GITHUB_REPOSITORY:?}" "${RUN_URL:?}"

existing=$(gh issue list --repo "$GITHUB_REPOSITORY" --state open --search "\"$title\" in:title" --json number,title \
  --jq "map(select(.title == \"$title\")) | .[0].number // empty")

case "$status" in
  failure)
    if [ -n "$existing" ]; then
      gh issue comment "$existing" --repo "$GITHUB_REPOSITORY" --body "Failed again: $RUN_URL"$'\n\n'"$body"
    else
      gh issue create --repo "$GITHUB_REPOSITORY" --title "$title" --body "$body"
    fi ;;
  success)
    if [ -n "$existing" ]; then
      gh issue close "$existing" --repo "$GITHUB_REPOSITORY" --comment "Green again: $RUN_URL"
    fi ;;
  *)
    echo "Usage: $0 <failure|success> <title> <body>" >&2
    exit 2 ;;
esac
