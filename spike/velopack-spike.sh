#!/usr/bin/env bash
# Throwaway F28 spike (claude-working-directory/plans/128-velopack.md): packs the spike app as 1.0.0 and 1.0.1 with
# vpk, installs 1.0.0, updates it from a local feed and reports what happened. Removed before merge.
# Usage: spike/velopack-spike.sh <rid> <channel> [mac sign: none|adhoc] [quarantine: no|yes]
set -uo pipefail

rid="$1"
channel="$2"
mac_sign="${3:-none}"
quarantine="${4:-no}"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
work="${RUNNER_TEMP:-/tmp}/vspike"
rm -rf "$work"
mkdir -p "$work/releases" "$work/v1"
exe_name=VelopackSpike
publish_args=()
case "$rid" in
  win-*) exe_name=VelopackSpike.exe; publish_args=(-p:IncludeNativeLibrariesForSelfExtract=true) ;;
  linux-*) publish_args=(-p:IncludeNativeLibrariesForSelfExtract=true) ;;
esac

exec > >(tee "$work/log.txt") 2>&1
section() { echo; echo "===== $* ====="; }

pack() {
  local version="$1"
  section "publish + pack $version"
  dotnet publish "$root/spike/VelopackSpike/VelopackSpike.csproj" -c Release -r "$rid" --self-contained \
    -p:PublishSingleFile=true -p:Version="$version" ${publish_args[@]+"${publish_args[@]}"} -o "$work/pub-$version" || exit 1
  local extra=()
  if [ "$mac_sign" = adhoc ]; then extra=(--signAppIdentity "-"); fi
  vpk pack --packId VelopackSpike --packVersion "$version" --packDir "$work/pub-$version" --mainExe "$exe_name" \
    --packTitle "Velopack Spike" --channel "$channel" --outputDir "$work/releases" ${extra[@]+"${extra[@]}"}
  local code=$?
  echo "vpk pack exit code: $code"
  [ "$code" -eq 0 ] || exit 1
  ls -la "$work/releases"
}

pack 1.0.0
cp -R "$work/releases/." "$work/v1/"
pack 1.0.1
section "feed after 1.0.1"
ls -la "$work/releases"
for f in "$work"/releases/releases.*.json; do echo "--- $f"; cat "$f"; echo; done

installed_exe=""
case "$rid" in
  win-*)
    section "install 1.0.0 with Setup.exe --silent"
    setup="$(ls "$work"/v1/*Setup.exe | head -n1)"
    "$setup" --silent; echo "setup exit code: $?"
    installed_exe="$LOCALAPPDATA/VelopackSpike/current/VelopackSpike.exe"
    ls -la "$LOCALAPPDATA/VelopackSpike" "$LOCALAPPDATA/VelopackSpike/current"
    ;;
  linux-*)
    section "AppImage without libfuse2"
    ldconfig -p | grep -i fuse || echo "(no libfuse in ldconfig)"
    command -v fusermount fusermount3 || true
    mkdir -p "$HOME/apps"
    cp "$(ls "$work"/v1/*.AppImage | head -n1)" "$HOME/apps/VelopackSpike.AppImage"
    chmod +x "$HOME/apps/VelopackSpike.AppImage"
    installed_exe="$HOME/apps/VelopackSpike.AppImage"
    "$installed_exe" info; echo "direct run exit code: $?"
    section "AppImage in a container without FUSE (ubuntu:24.04)"
    docker run --rm -v "$HOME/apps:/apps:ro" ubuntu:24.04 /apps/VelopackSpike.AppImage info
    echo "container direct run exit code: $?"
    docker run --rm -e APPIMAGE_EXTRACT_AND_RUN=1 -v "$HOME/apps:/apps:ro" ubuntu:24.04 /apps/VelopackSpike.AppImage info
    echo "container APPIMAGE_EXTRACT_AND_RUN exit code: $?"
    docker run --rm -v "$HOME/apps:/apps:ro" ubuntu:24.04 /apps/VelopackSpike.AppImage --appimage-extract-and-run info
    echo "container --appimage-extract-and-run exit code: $?"
    ;;
  osx-*)
    section "vpk outputs: signatures"
    mkdir -p "$HOME/Applications"
    ditto -x -k "$(ls "$work"/v1/*Portable.zip | head -n1)" "$HOME/Applications"
    app="$(find "$HOME/Applications" -maxdepth 1 -name '*.app' | head -n1)"
    echo "app bundle: $app"
    find "$app" -maxdepth 3 | head -n 40
    codesign -dv --verbose=4 "$app" 2>&1; echo "codesign -dv exit code: $?"
    codesign --verify --deep --strict --verbose=2 "$app" 2>&1; echo "codesign --verify exit code: $?"
    for f in "$app"/Contents/MacOS/*; do echo "--- $f"; file "$f"; codesign -dv "$f" 2>&1 | grep -E 'Signature|flags|not signed' ; done
    spctl --status 2>&1 || true
    spctl --assess --type execute --verbose "$app" 2>&1; echo "spctl assess exit code: $?"
    pkgutil --check-signature "$(ls "$work"/v1/*.pkg | head -n1)" 2>&1 || true
    if [ "$quarantine" = yes ]; then
      section "quarantine the installed app like a browser download"
      xattr -w -r com.apple.quarantine "0081;$(printf %x "$(date +%s)");Safari;" "$app"
      xattr -l "$app"
    fi
    installed_exe="$app/Contents/MacOS/VelopackSpike"
    ;;
esac

section "run installed 1.0.0"
"$installed_exe" info; echo "info exit code: $?"
section "update to 1.0.1 from the local feed"
"$installed_exe" update "$work/releases"; echo "update exit code: $?"
result=failed
for _ in $(seq 1 45); do
  sleep 2
  out="$("$installed_exe" info 2>&1)"
  if echo "$out" | grep -q 'version=1.0.1'; then result=passed; break; fi
done
section "after update"
echo "$out"
cat "${TMPDIR:-/tmp}/velopack-spike-hooks.log" 2>/dev/null || cat "$work/../velopack-spike-hooks.log" 2>/dev/null || true
find "${TMPDIR:-/tmp}" -maxdepth 1 -name 'velopack-spike-hooks.log' -exec cat {} \; 2>/dev/null || true
case "$rid" in
  osx-*)
    codesign -dv --verbose=4 "$app" 2>&1; echo "codesign -dv exit code: $?"
    codesign --verify --deep --strict --verbose=2 "$app" 2>&1; echo "codesign --verify exit code: $?"
    xattr -l "$app" || true
    ;;
  linux-*) ls -la "$HOME/apps" ;;
  win-*) ls -la "$LOCALAPPDATA/VelopackSpike" "$LOCALAPPDATA/VelopackSpike/current" ;;
esac
section "summary"
grep -E 'exit code|Signature=|Authority=|flags=|valid on disk|satisfies|quarantine|version=|restarted|first-run|after-update|SPIKE|Status:|fusermount' "$work/log.txt" | grep -v '^+' | head -n 80
echo "SPIKE RESULT $rid $channel sign=$mac_sign quarantine=$quarantine: update $result"
[ "$result" = passed ]
