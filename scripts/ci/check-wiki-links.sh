#!/usr/bin/env bash
# Checks the wiki's source in docs/wiki (published to the GitHub wiki by .github/workflows/wiki.yml) before it goes
# out: every link to a wiki page of this repository names a page that exists in the folder, and every image link
# names a file that exists. External links are left to the health workflow's link check.
# Usage: scripts/ci/check-wiki-links.sh [<wiki folder>] [<owner/repo>]
set -euo pipefail

folder="${1:-docs/wiki}"
repo="${2:-Yuri1986/Quasimorph-Mod-Manager}"
wiki_url="https://github.com/$repo/wiki"
failures=0

fail() {
  echo "::error file=$1::$2"
  failures=$((failures + 1))
}

shopt -s nullglob
pages=("$folder"/*.md)
if [ "${#pages[@]}" -eq 0 ]; then
  echo "::error::No wiki pages in $folder"
  exit 1
fi
if [ ! -f "$folder/Home.md" ]; then
  fail "$folder" "The wiki has no Home.md"
fi

for page in "${pages[@]}"; do
  # Links to wiki pages: <wiki url>, <wiki url>/<Page> or <wiki url>/<Page>#<anchor>.
  while IFS= read -r link; do
    name="${link#"$wiki_url"}"
    name="${name#/}"
    name="${name%%#*}"
    [ -z "$name" ] && name="Home"
    if [ ! -f "$folder/$name.md" ]; then
      fail "$page" "Link to a wiki page that doesn't exist: $link"
    fi
  done < <(grep -oE "\(${wiki_url//./\\.}(/[^)#[:space:]]*)?(#[^)[:space:]]*)?\)" "$page" | tr -d '()' || true)

  # Image links, relative to the wiki folder.
  while IFS= read -r image; do
    if [ ! -f "$folder/$image" ]; then
      fail "$page" "Image that doesn't exist: $image"
    fi
  done < <(grep -oE '!\[[^]]*\]\([^)[:space:]]+\)' "$page" | sed -E 's/^!\[[^]]*\]\(([^)]+)\)$/\1/' | grep -vE '^https?://' || true)
done

if [ "$failures" -gt 0 ]; then
  echo "$failures broken wiki link(s)"
  exit 1
fi
echo "Wiki links OK (${#pages[@]} pages)"
