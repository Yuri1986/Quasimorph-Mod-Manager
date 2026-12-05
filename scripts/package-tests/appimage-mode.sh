#!/usr/bin/env bash
# Starts an AppImage and reports how its runtime ran QMM: "mounted" (its folder is a FUSE mount) or "extracted" (the
# self-extract fallback when FUSE is missing; the runtime then extracts to a plain folder, also named /tmp/.mount_*
# by Velopack's static runtime, or appimage_extracted_*). Checks the result against the expected mode when one is given.
# Usage: scripts/package-tests/appimage-mode.sh <AppImage> [mounted|extracted]
# Run it under xvfb-run when there is no display.
set -euo pipefail

if [ "$#" -lt 1 ] || [ "$#" -gt 2 ]; then
  echo "usage: $0 <AppImage> [mounted|extracted]" >&2
  exit 2
fi

appimage="$1"
expected="${2:-}"
app_data="$(mktemp -d)"
"$appimage" --app-data "$app_data" > "$app_data/output.txt" 2>&1 &
runtime=$!
cleanup() {
  pkill -P "$runtime" 2> /dev/null || true
  kill "$runtime" 2> /dev/null || true
  for exe in /proc/[0-9]*/exe; do
    case "$(readlink "$exe" 2> /dev/null)" in */.mount_*/QMM | */appimage_extracted_*/QMM) kill "$(basename "$(dirname "$exe")")" 2> /dev/null || true ;; esac
  done
  wait 2> /dev/null || true
  rm -rf "$app_data"
}
trap cleanup EXIT

mode=""
for _ in $(seq 1 60); do
  for exe in /proc/[0-9]*/exe; do
    path="$(readlink "$exe" 2> /dev/null || true)"
    case "$path" in
      */.mount_*/QMM | */appimage_extracted_*/QMM)
        root="${path%/usr/bin/QMM}"
        root="${root%/QMM}"
        if awk -v root="$root" '$2 == root && $3 ~ /fuse/ { found = 1 } END { exit !found }' /proc/mounts; then
          mode=mounted
        else
          mode=extracted
        fi ;;
    esac
  done
  [ -n "$mode" ] && break
  if ! kill -0 "$runtime" 2> /dev/null; then break; fi
  sleep 1
done

echo "AppImage runtime output:"
cat "$app_data/output.txt" || true
if [ -z "$mode" ]; then
  echo "::error::QMM didn't start from $appimage"
  exit 1
fi

echo "AppImage mode: $mode"
if [ -n "$expected" ] && [ "$mode" != "$expected" ]; then
  echo "::error::$appimage ran $mode, expected $expected"
  exit 1
fi
