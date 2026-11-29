---
description: Run the default tests on Linux inside the Docker test image
---
Run the Linux test suite in Docker (works on Windows with Docker Desktop).

1. `scripts/test-linux.sh` (or `pwsh -NoProfile -File scripts/test-linux.ps1`), which runs
   `docker compose -f docker/compose.yaml run --rm tests`.
2. The first run builds the image (`docker/linux-test.Dockerfile`) and takes several minutes.
3. Report the per-project totals from the output, and the failing tests with their messages.
