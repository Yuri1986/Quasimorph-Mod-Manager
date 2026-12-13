#!/usr/bin/env bash
# Decides how much of the full suite a pull request runs (ADR 0015). Reads the changed paths, one per line, on stdin
# and prints two lines for $GITHUB_OUTPUT:
# - "e2e=true" unless every path is docs only (docs, Markdown, Claude's working files, issue templates, the licence,
#   and the repository files that only GitHub reads: CODEOWNERS and dependabot.yml);
# - "packages=true" when any path can change what the package tests or the Docker test image check (packaging,
#   installer, release scripts, self-update, platform code, the image, the SDK pin, package versions).
#
#   git diff --name-only HEAD^1 HEAD | scripts/ci/pr-test-scope.sh >> "$GITHUB_OUTPUT"
set -euo pipefail

e2e=false
packages=false
while IFS= read -r path || [ -n "$path" ]; do
  [ -n "$path" ] || continue
  case "$path" in
    *.md | docs/* | claude-working-directory/* | .claude/* | .github/ISSUE_TEMPLATE/* | .lycheeignore | LICENSE | \
      .github/CODEOWNERS | .github/dependabot.yml) ;;
    *) e2e=true ;;
  esac
  case "$path" in
    docker/* | global.json | Directory.Packages.props | \
      scripts/ci/* | scripts/installer/* | scripts/linux-confirmation/* | scripts/package-tests/* | \
      scripts/test-linux.* | scripts/verify-release-assets.sh | \
      src/QMM.App/SelfUpdate/* | src/QMM.Platform/* | tests/QMM.Tests.E2E/Packaging/* | \
      .github/workflows/full-suite.yml | .github/workflows/packages.yml | .github/workflows/linux-docker.yml | \
      .github/workflows/release.yml)
      packages=true
      ;;
  esac
done
echo "e2e=$e2e"
echo "packages=$packages"
