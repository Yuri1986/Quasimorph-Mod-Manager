#!/usr/bin/env bash
# Tests scripts/ci/app-changed.sh. Run: scripts/tests/app-changed.test.sh
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
script="$root/scripts/ci/app-changed.sh"
failures=0

# A small repository whose tags hold different package versions.
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
cd "$work"
git init -q
git config user.name test
git config user.email test@example.invalid
git config commit.gpgsign false

packages() {
  local tag="$1" app="$2" analyzer="$3" test="$4"
  cat > Directory.Packages.props <<EOF
<Project>
  <ItemGroup Label="App">
    <PackageVersion Include="Avalonia" Version="$app" />
  </ItemGroup>
  <ItemGroup Label="Tests">
    <PackageVersion Include="TUnit" Version="$test" />
  </ItemGroup>
  <ItemGroup Label="Analyzers">
    <PackageVersion Include="Analyzer" Version="$analyzer" />
  </ItemGroup>
</Project>
EOF
  git add -A
  git commit -q -m "$tag"
  git tag "$tag"
}

git commit -q --allow-empty -m none
git tag none
packages base 1 1 1
packages tests-bump 1 1 2
packages app-bump 2 1 2
packages analyzer-bump 2 2 2

check() {
  local name="$1" paths="$2" expected="$3" base="${4:-base}" head="${5:-app-bump}" actual
  actual="$(printf '%s' "$paths" | "$script" "$base" "$head")"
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
check "app package version" $'Directory.Packages.props\n' "app=true" tests-bump app-bump
check "app and test package versions" $'Directory.Packages.props\n' "app=true" base app-bump
check "analyzer version after the Tests group" $'Directory.Packages.props\n' "app=true" app-bump analyzer-bump
check "test package version only" $'Directory.Packages.props\n' "app=false" base tests-bump
check "test package version and app code" $'Directory.Packages.props\nsrc/QMM.App/App.axaml\n' "app=true" base tests-bump
check "new package versions file" $'Directory.Packages.props\n' "app=true" none base
check "package versions against the empty tree" $'Directory.Packages.props\n' "app=true" "$(git hash-object -t tree /dev/null)" base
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

# The Tests group of the real file must hold no package that a project in src uses, or its updates would go unnoticed.
test_packages="$(awk '
  /<ItemGroup Label="Tests">/ { tests = 1 }
  tests { print }
  /<\/ItemGroup>/ { tests = 0 }' "$root/Directory.Packages.props" | sed -n 's/.*<PackageVersion Include="\([^"]*\)".*/\1/p')"
if [ -z "$test_packages" ]; then
  echo "FAIL Directory.Packages.props has no <ItemGroup Label=\"Tests\"> with packages"
  failures=$((failures + 1))
fi
while IFS= read -r package; do
  [ -n "$package" ] || continue
  if grep -rqF --include='*.csproj' --include='*.props' --include='*.targets' "<PackageReference Include=\"$package\"" "$root/src"; then
    echo "FAIL $package is in the Tests group of Directory.Packages.props but a project in src uses it"
    failures=$((failures + 1))
  fi
done <<< "$test_packages"

[ "$failures" -eq 0 ] || exit 1
