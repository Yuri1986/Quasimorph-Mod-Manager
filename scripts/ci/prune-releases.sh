#!/usr/bin/env bash
# Deletes the releases and tags that a stable release <tag> replaces (ADR 0013, docs/releasing.md): every release
# candidate and developer build below it (scripts/ci/versions.sh prune). Release candidates and developer builds
# prune nothing: their history stays until the stable release. Deleting a release drops its assets. Stable tags are
# never touched. Run it after post-release verification, which updates from the previous release of the same kind.
#
#   scripts/ci/prune-releases.sh <tag>
#
# Needs GH_TOKEN (contents: write) and GITHUB_REPOSITORY. A tag the v* tag ruleset protects can't be deleted: that is a
# warning, not a failure (the ruleset must exclude v*-*, docs/releasing.md); the release itself is still deleted.
set -euo pipefail

tag="$1"
: "${GITHUB_REPOSITORY:?}"
versions="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/versions.sh"

tags=$(gh api --paginate "repos/$GITHUB_REPOSITORY/git/matching-refs/tags/v" --jq '.[].ref | sub("^refs/tags/"; "")')
releases=$(gh api --paginate "repos/$GITHUB_REPOSITORY/releases?per_page=100" --jq '.[].tag_name')
doomed=$(printf '%s\n%s\n' "$tags" "$releases" | sort -u | "$versions" prune "$tag")

if [ -z "$doomed" ]; then
  echo "Nothing to prune for $tag."
  exit 0
fi

while read -r old; do
  [ -z "$old" ] && continue
  if printf '%s\n' "$releases" | grep -qxF -- "$old"; then
    gh release delete "$old" --repo "$GITHUB_REPOSITORY" --yes
    echo "Deleted the release $old"
  fi
  if printf '%s\n' "$tags" | grep -qxF -- "$old"; then
    if gh api -X DELETE "repos/$GITHUB_REPOSITORY/git/refs/tags/$old" > /dev/null 2>&1; then
      echo "Deleted the tag $old"
    else
      echo "::warning::Couldn't delete the tag $old; the v* tag ruleset must exclude v*-* (docs/releasing.md)"
    fi
  fi
done <<< "$doomed"
