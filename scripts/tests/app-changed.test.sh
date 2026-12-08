#!/usr/bin/env bash
# Tests scripts/ci/app-changed.sh. Run: scripts/tests/app-changed.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/ci/app-changed.sh"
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

check "app code" $'src/QMM.Core/Mods/Services/ModInstaller.cs\n' "app=true"
check "app resource" $'src/QMM.App/Assets/workshop.js\n' "app=true"
check "build settings" $'Directory.Build.props\n' "app=true"
check "package versions" $'Directory.Packages.props\n' "app=true"
check "SDK pin" $'global.json\n' "app=true"
check "solution" $'QMM.slnx\n' "app=true"
check "installer script" $'scripts/installer/windows/QMM.iss\n' "app=true"
check "packages workflow" $'.github/workflows/packages.yml\n' "app=true"
check "docs and app code" $'docs/spec.md\nsrc/QMM.Platform/Windows/Trash/Services/WindowsTrash.cs\n' "app=true"
check "last line without a newline" $'README.md\nsrc/QMM.App/App.axaml' "app=true"
check "docs only" $'docs/spec.md\nREADME.md\ndocs/decisions/0013-versions-channels-and-developer-builds.md\nLICENSE\n' "app=false"
check "Markdown under src" $'src/QMM.App/README.md\n' "app=false"
check "tests only" $'tests/QMM.Tests.Unit/Mods/WhenSorting/ForCycle.cs\ntests/QMM.Tests.E2E/Packaging/WhenRefusingTheUpdate/ShouldOfferItAgainFromTheMenu.cs\n' "app=false"
check "CI scripts and workflows" $'scripts/ci/versions.sh\nscripts/package-tests/windows-installer.ps1\n.github/workflows/nightly.yml\n.github/workflows/release.yml\n' "app=false"
check "Docker test image" $'docker/linux-test.Dockerfile\n' "app=false"
check "Claude files" $'.claude/settings.json\nclaude-working-directory/plans/1.md\nCLAUDE.md\n' "app=false"
check "nothing changed" "" "app=false"

[ "$failures" -eq 0 ] || exit 1
