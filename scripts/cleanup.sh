#!/usr/bin/env bash
# Formats the whole solution with dotnet format (the cleanup step CI checks with git diff --exit-code).
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet format QMM.slnx --severity info
dotnet format QMM.slnx --verify-no-changes --severity info
