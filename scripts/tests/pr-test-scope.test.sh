#!/usr/bin/env bash
# Tests scripts/ci/pr-test-scope.sh. Run: scripts/tests/pr-test-scope.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/pr-test-scope.sh"
failures=0

check() {
  local name="$1" paths="$2" expected="$3" actual
  actual="$(printf '%s' "$paths" | "$script")"
  if [ "$actual" = "$expected" ]; then
    echo "ok   $name"
  else
    echo "FAIL $name: expected '$expected', got '$actual'"
    failures=$((failures + 1))
  fi
}

check "app code only: E2E alone" $'src/QMM.App/Library/Views/LibraryView.axaml\nsrc/QMM.Core/Mods/Services/ModInstaller.cs\n' "packages=false"
check "tests only: E2E alone" $'tests/QMM.Tests.Unit/Mods/WhenSorting/ForCycle.cs\ntests/QMM.Tests.E2E/Library/WhenRemoving/ShouldTrash.cs\n' "packages=false"
check "build workflow: E2E alone" $'.github/workflows/build.yml\n' "packages=false"
check "platform code" $'src/QMM.Core/Mods/Services/ModInstaller.cs\nsrc/QMM.Platform/Linux/Desktop/Services/LinuxDesktopIntegration.cs\n' "packages=true"
check "self-update" $'src/QMM.App/SelfUpdate/Services/VelopackUpdater.cs\n' "packages=true"
check "installer script" $'scripts/installer/windows/QMM.iss\n' "packages=true"
check "package tests" $'scripts/package-tests/windows-installer.ps1\n' "packages=true"
check "release script" $'scripts/ci/versions.sh\n' "packages=true"
check "packaged E2E tests" $'tests/QMM.Tests.E2E/Packaging/WhenRefusingTheUpdate/ShouldOfferItAgainFromTheMenu.cs\n' "packages=true"
check "Docker image" $'docker/linux-test.Dockerfile\n' "packages=true"
check "SDK pin" $'global.json\n' "packages=true"
check "package versions" $'Directory.Packages.props\n' "packages=true"
check "packages workflow" $'.github/workflows/packages.yml\n' "packages=true"
check "last line without a newline" $'README.md\nsrc/QMM.Platform/Shared/DependencyInjection/X.cs' "packages=true"
check "nothing changed" "" "packages=false"

[ "$failures" -eq 0 ] || exit 1
