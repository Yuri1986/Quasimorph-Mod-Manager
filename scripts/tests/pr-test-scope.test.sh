#!/usr/bin/env bash
# Tests scripts/ci/pr-test-scope.sh. Run: scripts/tests/pr-test-scope.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/pr-test-scope.sh"
failures=0

check() {
  local name="$1" paths="$2" expected="$3" actual
  actual="$(printf '%s' "$paths" | "$script" | paste -sd " " -)"
  if [ "$actual" = "$expected" ]; then
    echo "ok   $name"
  else
    echo "FAIL $name: expected '$expected', got '$actual'"
    failures=$((failures + 1))
  fi
}

check "app code only: E2E alone" $'src/QMM.App/Library/Views/LibraryView.axaml\nsrc/QMM.Core/Mods/Services/ModInstaller.cs\n' "e2e=true packages=false"
check "tests only: E2E alone" $'tests/QMM.Tests.Unit/Mods/WhenSorting/ForCycle.cs\ntests/QMM.Tests.E2E/Library/WhenRemoving/ShouldTrash.cs\n' "e2e=true packages=false"
check "build workflow: E2E alone" $'.github/workflows/build.yml\n' "e2e=true packages=false"
check "platform code" $'src/QMM.Core/Mods/Services/ModInstaller.cs\nsrc/QMM.Platform/Linux/Desktop/Services/LinuxDesktopIntegration.cs\n' "e2e=true packages=true"
check "self-update" $'src/QMM.App/SelfUpdate/Services/VelopackUpdater.cs\n' "e2e=true packages=true"
check "installer script" $'scripts/installer/windows/QMM.iss\n' "e2e=true packages=true"
check "package tests" $'scripts/package-tests/windows-installer.ps1\n' "e2e=true packages=true"
check "release script" $'scripts/ci/versions.sh\n' "e2e=true packages=true"
check "packaged E2E tests" $'tests/QMM.Tests.E2E/Packaging/WhenRefusingTheUpdate/ShouldOfferItAgainFromTheMenu.cs\n' "e2e=true packages=true"
check "Docker image" $'docker/linux-test.Dockerfile\n' "e2e=true packages=true"
check "SDK pin" $'global.json\n' "e2e=true packages=true"
check "package versions" $'Directory.Packages.props\n' "e2e=true packages=true"
check "packages workflow" $'.github/workflows/packages.yml\n' "e2e=true packages=true"
check "last line without a newline" $'README.md\nsrc/QMM.Platform/Shared/DependencyInjection/X.cs' "e2e=true packages=true"
check "docs only: build alone" $'docs/spec.md\nREADME.md\nclaude-working-directory/plans/1.md\n.claude/skills/x/SKILL.md\nLICENSE\n' "e2e=false packages=false"
check "GitHub-only files: build alone" $'.github/CODEOWNERS\n.github/dependabot.yml\n.github/pull_request_template.md\n' "e2e=false packages=false"
check "docs and a script test" $'docs/spec.md\nscripts/tests/versions.test.sh\n' "e2e=true packages=false"
check "docs and platform code" $'docs/spec.md\nsrc/QMM.Platform/Windows/Trash/Services/WindowsTrash.cs\n' "e2e=true packages=true"
check "nothing changed" "" "e2e=false packages=false"

[ "$failures" -eq 0 ] || exit 1
