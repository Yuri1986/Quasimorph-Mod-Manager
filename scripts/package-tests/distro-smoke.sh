#!/usr/bin/env bash
# Smoke test of a packaged QMM inside a bare distro container (plan 130, distro matrix): --version prints the version,
# and the app opens its main window under Xvfb with an empty app-data folder and exits cleanly
# (--exit-after-startup). On failure it lists the shared libraries the executable can't find.
# Usage: scripts/package-tests/distro-smoke.sh <executable> <version>
set -euo pipefail

if [ "$#" -ne 2 ]; then
  echo "usage: $0 <executable> <version>" >&2
  exit 2
fi

app="$1"
version="$2"
app_data="$(mktemp -d)"
trap 'rm -rf "$app_data"' EXIT

diagnose() {
  echo "--- QMM output ---"
  cat "$app_data/output.txt" 2> /dev/null || true
  echo "--- newest log ---"
  find "$app_data/logs" -name '*.log' -exec tail -n 40 {} \; 2> /dev/null || true
  # The single-file host extracts Avalonia's native libraries next to it on first start.
  echo "--- missing shared libraries ---"
  find "${DOTNET_BUNDLE_EXTRACT_BASE_DIR:-${TMPDIR:-/tmp}/.net}" "$HOME/.net" -name '*.so*' 2> /dev/null \
    | while read -r library; do ldd "$library" 2> /dev/null | grep 'not found' | sed "s|^|$(basename "$library"): |"; done | sort -u
}

version_output="$("$app" --version 2> "$app_data/output.txt" | tr -d '\r')" || true
if [ "$version_output" != "$version" ]; then
  echo "::error::$app --version printed '$version_output', expected '$version'"
  diagnose
  exit 1
fi
echo "--version: $version_output"

status=0
timeout 180 xvfb-run -a "$app" --app-data "$app_data" --exit-after-startup > "$app_data/output.txt" 2>&1 || status=$?
if [ "$status" -ne 0 ]; then
  echo "::error::$app didn't open its main window and exit cleanly (exit code $status)"
  diagnose
  exit 1
fi
echo "Main window opened and QMM exited cleanly"
