#!/usr/bin/env bash
# Fails when src/QMM.App/Assets/workshop.js changed between two commits without a higher version on its first line
# ("// qmm-workshop-script: N", spec "In-page badges"). An <AppData>/workshop.js copy replaces the bundled script only
# when its version is higher, so a changed script with the old number could be masked by a stale copy.
# Usage: scripts/check-workshop-script-version.sh <base commit> [<head commit, default HEAD>]
set -euo pipefail

if [ $# -lt 1 ] || [ $# -gt 2 ]; then
  echo "Usage: $0 <base commit> [<head commit>]" >&2
  exit 2
fi

base="$1"
head="${2:-HEAD}"
file="src/QMM.App/Assets/workshop.js"

# Prints the version on the script's first line at a commit, or nothing (no file, or no version line).
version_at() {
  git show "$1:$file" 2> /dev/null | head -n 1 | sed 's/^\xEF\xBB\xBF//; s/\r$//' \
    | sed -nE 's#^[[:space:]]*//[[:space:]]*qmm-workshop-script[[:space:]]*:[[:space:]]*([0-9]+)[[:space:]]*$#\1#p' || true
}

if git diff --quiet "$base" "$head" -- "$file"; then
  echo "$file is unchanged."
  exit 0
fi

if ! git cat-file -e "$head:$file" 2> /dev/null; then
  echo "::error file=$file::$file was removed; QMM ships it next to the executable."
  exit 1
fi

new="$(version_at "$head")"
old="$(version_at "$base")"
if [ -z "$new" ]; then
  echo "::error file=$file,line=1::$file changed, but its first line isn't \"// qmm-workshop-script: <version>\"."
  exit 1
fi

# Strip leading zeros so the numbers compare as decimals.
new=$((10#$new))
if [ -n "$old" ] && [ "$new" -le "$((10#$old))" ]; then
  echo "::error file=$file,line=1::$file changed, so raise its version above $((10#$old)) (it is $new)."
  exit 1
fi

echo "$file changed and its version went from ${old:-none} to $new."
