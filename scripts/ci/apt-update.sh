#!/usr/bin/env bash
# Runs `apt-get update` on a hosted Ubuntu runner so that a package source QMM doesn't use can't fail the job. Run it as
# root: `sudo scripts/ci/apt-update.sh`, then `sudo apt-get install ...` as before.
#
# The runner image ships Microsoft's package source (packages.microsoft.com). QMM installs nothing from it (.NET comes
# from setup-dotnet), but apt fails the whole update when any source fails, and on 2026-12-13 that server answered
# 403 for a minute, which failed a release (run 49135700721). So:
#   1. Every source file that names packages.microsoft.com is renamed to *.disabled, which apt ignores.
#   2. The update is tried up to 3 times, 15 s and then 30 s apart, for a short outage of Ubuntu's own mirrors.
#
# For the tests: APT_SOURCES_DIR (default /etc/apt/sources.list.d), APT_GET (default apt-get) and APT_RETRY_DELAY
# (seconds before the first retry, default 15; the second waits twice as long).
set -euo pipefail

sources_dir="${APT_SOURCES_DIR:-/etc/apt/sources.list.d}"
apt_get="${APT_GET:-apt-get}"
delay="${APT_RETRY_DELAY:-15}"
attempts=3

if [ -d "$sources_dir" ]; then
  while IFS= read -r -d '' file; do
    if grep -q 'packages\.microsoft\.com' "$file"; then
      mv "$file" "$file.disabled"
      echo "Disabled the unused package source $(basename "$file")"
    fi
  done < <(find "$sources_dir" -maxdepth 1 -type f \( -name '*.list' -o -name '*.sources' \) -print0)
fi

for attempt in $(seq 1 "$attempts"); do
  if "$apt_get" update -o Acquire::Retries=3; then
    exit 0
  fi
  if [ "$attempt" -lt "$attempts" ]; then
    echo "::warning::apt-get update failed (attempt $attempt of $attempts); trying again in $delay s"
    sleep "$delay"
    delay=$((delay * 2))
  fi
done

echo "::error::apt-get update failed $attempts times"
exit 1
