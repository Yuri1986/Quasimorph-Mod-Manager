#!/usr/bin/env bash
# Tests scripts/verify-release-assets.sh against generated folders. Run: scripts/tests/verify-release-assets.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/verify-release-assets.sh"
root="$(mktemp -d)"
trap 'rm -rf "$root"' EXIT
version="1.2.0-beta.1"
failures=0

if command -v sha256sum > /dev/null; then sha=(sha256sum); else sha=(shasum -a 256); fi

# Creates a complete, valid release folder and prints its path.
make_release() {
  local dir="$root/$1"
  mkdir -p "$dir"
  local id=QuasimorphModManager name
  for name in "QMM-$version-win-x64.zip" "QMM-$version-linux-x64.tar.gz" "$id-win-x64-Setup.exe" \
    "$id-win-x64-Portable.zip" "$id-linux-x64.AppImage"; do
    echo "content of $name" > "$dir/$name"
  done
  for rid in win-x64 linux-x64; do
    for name in "$id-$version-$rid-full.nupkg" "releases.$rid.json" "assets.$rid.json" "RELEASES-$rid"; do
      echo "content of $name" > "$dir/$name"
    done
  done
  (cd "$dir" && "${sha[@]}" -- * > SHA256SUMS.txt)
  echo "$dir"
}

expect() {
  local outcome="$1" name="$2" dir="$3"
  if "$script" "$dir" "$version" > "$root/$name.log" 2>&1; then actual=pass; else actual=fail; fi
  if [ "$actual" = "$outcome" ]; then
    echo "ok   $name"
  else
    echo "FAIL $name (expected $outcome, got $actual)"
    sed 's/^/     /' "$root/$name.log"
    failures=$((failures + 1))
  fi
}

expect pass "complete release" "$(make_release complete)"

dir="$(make_release missing-asset)"
rm "$dir/QMM-$version-linux-x64.tar.gz"
expect fail "missing asset" "$dir"

dir="$(make_release missing-velopack-asset)"
rm "$dir/releases.linux-x64.json"
expect fail "missing Velopack asset" "$dir"

dir="$(make_release missing-velopack-installer)"
rm "$dir/QuasimorphModManager-win-x64-Setup.exe"
expect fail "missing Velopack installer" "$dir"

dir="$(make_release stray-macos-asset)"
echo "content" > "$dir/QMM-$version-osx-arm64.zip"
expect fail "macOS asset (macOS isn't shipped)" "$dir"

dir="$(make_release extra-file)"
echo extra > "$dir/notes.txt"
expect fail "extra file" "$dir"

# Assets named for 1.2.0-beta.1 don't satisfy a check for 1.2.0.
version_checked="1.2.0"
dir="$(make_release wrong-version)"
if "$script" "$dir" "$version_checked" > /dev/null 2>&1; then
  echo "FAIL assets of another version (accepted)"
  failures=$((failures + 1))
else
  echo "ok   assets of another version"
fi

dir="$(make_release no-sums)"
rm "$dir/SHA256SUMS.txt"
expect fail "missing SHA256SUMS.txt" "$dir"

dir="$(make_release tampered)"
echo tampered >> "$dir/QMM-$version-linux-x64.tar.gz"
expect fail "tampered asset" "$dir"

dir="$(make_release incomplete-sums)"
sed -i.bak '/QMM-.*win-x64/d' "$dir/SHA256SUMS.txt" && rm "$dir/SHA256SUMS.txt.bak"
expect fail "asset missing from SHA256SUMS.txt" "$dir"

if [ "$failures" -ne 0 ]; then
  echo "$failures test(s) failed"
  exit 1
fi
echo "All verify-release-assets tests passed."
