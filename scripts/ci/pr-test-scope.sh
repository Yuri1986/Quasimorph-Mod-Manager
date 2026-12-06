#!/usr/bin/env bash
# Decides how much of the full suite a pull request runs (ADR 0015). Reads the changed paths, one per line, on stdin
# and prints "packages=true" when any of them can change what the package tests or the Docker test image check
# (packaging, installer, release scripts, self-update, platform code, the image), else "packages=false". E2E runs for
# every pull request that starts the full suite at all; docs-only pull requests don't start it (its paths-ignore).
#
#   git diff --name-only HEAD^1 HEAD | scripts/ci/pr-test-scope.sh >> "$GITHUB_OUTPUT"
set -euo pipefail

packages=false
while IFS= read -r path || [ -n "$path" ]; do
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
echo "packages=$packages"
