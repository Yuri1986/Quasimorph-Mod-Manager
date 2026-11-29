#!/usr/bin/env bash
# Builds QMM.app from a macOS publish folder, ad-hoc signs it and zips it as QMM-<version>-<rid>.zip.
# Usage: scripts/package-macos.sh <publish folder> <version> <rid> <output folder>
# Runs on macOS only (codesign, ditto, plutil). Notarization is out of scope (see docs/spec.md, Release pipeline).
set -euo pipefail

if [ "$#" -ne 4 ]; then
  echo "usage: $0 <publish folder> <version> <rid> <output folder>" >&2
  exit 2
fi

publish_dir="$1"
version="$2"
rid="$3"
out_dir="$4"
repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
packaging="$repo_root/src/QMM.App/Packaging/MacOS"

# CFBundleShortVersionString allows only numbers and dots, so a pre-release suffix is dropped there.
short_version="${version%%-*}"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
app="$work/QMM.app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"

cp -R "$publish_dir"/. "$app/Contents/MacOS/"
# Debug symbols aren't shipped.
find "$app/Contents/MacOS" -name '*.pdb' -delete
chmod +x "$app/Contents/MacOS/QMM"
cp "$packaging/QMM.icns" "$app/Contents/Resources/QMM.icns"
sed -e "s/@VERSION@/$version/g" -e "s/@SHORT_VERSION@/$short_version/g" \
  "$packaging/Info.plist" > "$app/Contents/Info.plist"
plutil -lint "$app/Contents/Info.plist"

# Ad-hoc signature: Apple Silicon refuses to run unsigned arm64 code, and a consistent signature over the whole
# bundle lets users allow it once under Privacy & Security.
codesign --force --deep --sign - "$app"
codesign --verify --deep --strict --verbose=2 "$app"

mkdir -p "$out_dir"
# ditto keeps the signature, permissions and the QMM.app folder at the top of the zip.
ditto -c -k --sequesterRsrc --keepParent "$app" "$out_dir/QMM-$version-$rid.zip"
echo "Created $out_dir/QMM-$version-$rid.zip"
