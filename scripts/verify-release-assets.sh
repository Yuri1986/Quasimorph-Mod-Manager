#!/usr/bin/env bash
# Checks a release folder: exactly the asset names from docs/spec.md ("Release pipeline"), and a SHA256SUMS.txt
# that lists every asset once and verifies.
# Usage: scripts/verify-release-assets.sh <folder> <version>
set -euo pipefail

if [ "$#" -ne 2 ]; then
  echo "usage: $0 <folder> <version>" >&2
  exit 2
fi

dir="$1"
version="$2"
# Velopack's pack ID (see release.yml); its channel is the RID.
id=QuasimorphModManager
expected=(
  "QMM-$version-win-x64.zip"
  "QMM-$version-linux-x64.tar.gz"
  "QMM-$version-osx-arm64.zip"
  "QMM-$version-osx-x64.zip"
  "$id-win-x64-Setup.exe"
  "$id-win-x64-Portable.zip"
  "$id-linux-x64.AppImage"
  "$id-osx-arm64-Portable.zip"
  "$id-osx-x64-Portable.zip"
)
for rid in win-x64 linux-x64 osx-arm64 osx-x64; do
  expected+=(
    "$id-$version-$rid-full.nupkg"
    "releases.$rid.json"
    "assets.$rid.json"
    "RELEASES-$rid"
  )
done
failed=0
fail() {
  echo "error: $*" >&2
  failed=1
}

if command -v sha256sum > /dev/null; then sha=(sha256sum); else sha=(shasum -a 256); fi

actual="$(cd "$dir" && find . -maxdepth 1 -type f ! -name '.*' | sed 's|^\./||' | LC_ALL=C sort)"
wanted="$(printf '%s\n' "${expected[@]}" SHA256SUMS.txt | LC_ALL=C sort)"
if [ "$actual" != "$wanted" ]; then
  fail "assets don't match the spec"
  diff <(echo "$wanted") <(echo "$actual") >&2 || true
fi

sums="$dir/SHA256SUMS.txt"
if [ -f "$sums" ]; then
  listed="$(sed -E 's/^[0-9a-f]{64}  \*?//' "$sums" | LC_ALL=C sort)"
  if [ "$listed" != "$(printf '%s\n' "${expected[@]}" | LC_ALL=C sort)" ]; then
    fail "SHA256SUMS.txt must list each asset exactly once"
  fi
  if grep -Evq '^[0-9a-f]{64}  [^/]+$' "$sums"; then
    fail "SHA256SUMS.txt has a malformed line"
  fi
  if ! (cd "$dir" && "${sha[@]}" -c SHA256SUMS.txt); then
    fail "a checksum doesn't match"
  fi
fi

if [ "$failed" -ne 0 ]; then
  exit 1
fi
echo "Release assets for $version are complete and their checksums verify."
