#!/usr/bin/env bash
# Starts a packaged QMM once with an empty temporary app-data folder and checks the install kind it logs
# ("QMM install kind: Velopack" or "QMM install kind: manual ...", spec "QMM self-update").
# Usage: scripts/package-tests/check-install-kind.sh <executable> <Velopack|manual>
# On Linux, run it under xvfb-run when there is no display.
set -euo pipefail

if [ "$#" -ne 2 ]; then
  echo "usage: $0 <executable> <Velopack|manual>" >&2
  exit 2
fi

app="$1"
expected="$2"
app_data="$(mktemp -d)"
trap 'rm -rf "$app_data"' EXIT

# The smoke switch closes QMM as soon as the main window is open; the install kind is logged before that.
"$app" --app-data "$app_data" --exit-after-startup > /dev/null 2>&1 || true

log="$(find "$app_data/logs" -name '*.log' 2>/dev/null | head -n 1)"
if [ -z "$log" ]; then
  echo "::error::$app wrote no log file in $app_data/logs"
  exit 1
fi

line="$(grep -o 'QMM install kind: .*' "$log" | head -n 1 | tr -d '\r')"
echo "$app: $line"
case "$line" in
  "QMM install kind: $expected"*) ;;
  *)
    echo "::error::$app should log install kind '$expected'"
    exit 1 ;;
esac
