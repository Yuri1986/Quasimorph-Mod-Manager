#!/usr/bin/env bash
# Runs the default Linux tests (unit, integration, UI, smoke, WebScript) in the Docker test image.
set -euo pipefail
cd "$(dirname "$0")/.."
docker compose -f docker/compose.yaml run --rm --build tests "$@"
