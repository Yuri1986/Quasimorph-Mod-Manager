#!/usr/bin/env bash
# Decides whether the nightly run publishes a developer build (ADR 0013, amended 2026-12-08): only when what QMM ships
# changed. Reads the paths changed since the newest release of any kind, one per line, on stdin and
# prints "app=true" when any of them is on the allowlist below, else "app=false".
# The allowlist names what goes into the release files: the app's code and resources (src), the build settings, the
# SDK pin and package versions, the solution, the Windows installer script and packages.yml, which builds and packs the
# assets. Everything else (docs, Markdown, tests, CI scripts and other workflows, the Docker test image, Claude's files)
# still runs the nightly tests but publishes nothing, because the app would be the same.
# Directory.Packages.props counts only when it differs outside its <ItemGroup Label="Tests"> between <base> and <head>
# (maintainer, 2026-12-30): the packages in that group are used by the tests alone, so a new TUnit doesn't change the app.
#
# The same allowlist picks the pull requests listed in every release's notes (scripts/ci/release-notes.sh).
#
#   git diff --name-only "$base_tag" HEAD | scripts/ci/app-changed.sh "$base_tag" HEAD >> "$GITHUB_OUTPUT"
#
# Runs in the repository; <base> and <head> are commits, tags or trees.
set -euo pipefail
base="${1:?base}"
head="${2:?head}"
packages_file=Directory.Packages.props

# The package versions of <commit> without the Tests group; nothing when the commit doesn't have the file.
shipped_packages() {
  local entry
  entry="$(git ls-tree --full-tree "$1" -- "$packages_file")"
  [ -n "$entry" ] || return 0
  git show "$1:$packages_file" | awk '
    /<ItemGroup Label="Tests">/ { tests = 1 }
    !tests { print }
    /<\/ItemGroup>/ { tests = 0 }'
}

app=false
while IFS= read -r path || [ -n "$path" ]; do
  [ -n "$path" ] || continue
  case "$path" in
    *.md) ;;
    "$packages_file")
      before="$(shipped_packages "$base")"
      after="$(shipped_packages "$head")"
      if [ "$before" != "$after" ]; then app=true; fi
      ;;
    src/* | Directory.Build.props | global.json | *.slnx | *.sln | \
      scripts/installer/* | .github/workflows/packages.yml)
      app=true
      ;;
  esac
done
echo "app=$app"
