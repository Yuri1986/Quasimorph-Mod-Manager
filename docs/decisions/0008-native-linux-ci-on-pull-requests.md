# 0008 — Linux PR tests run natively; the Docker image is checked nightly

- Date: 2026-11-29
- Status: proposed in F26 (`plans/126-ci-speedups.md`); accepted when the maintainer merges it
- Amended by: ADR 0011 (CI workflow groups), which moved these jobs into `e2e.yml`, `packages.yml` and the full suite

## Context

The Linux PR job ran every step inside the Docker test image (`docker/linux-test.Dockerfile`) and took about 6 minutes,
while Windows took 2.5 and macOS 2. About 2.5 minutes of it was Docker overhead: freeing disk for the 2.6 GB image
(1:34), building it from the layer cache (0:40 plus buildx setup), and starting the container. The build also ran with
`-m:2` under a 6 GB memory cap so an out-of-memory kill stayed inside the container. The repository is now public, so
GitHub Actions minutes, the Actions cache and public GHCR packages are free; the user wants no paid runners or storage.

## Options

1. **Native `ubuntu-latest` on PRs, Docker job nightly.** Install the image's packages with `apt-get` on the runner and
   run the same steps as Windows and macOS. No disk cleanup, no image, no memory cap.
2. **Prebuilt image on GHCR**, rebuilt only when the Dockerfile changes. Free for a public package, but the job still
   pulls and unpacks about 2.6 GB and still needs the disk cleanup, which was the largest single cost. It also needs a
   publishing workflow with `packages: write`, a tagging scheme, and a fallback for PRs that change the Dockerfile
   (their image isn't published yet).

## Decision

Option 1.

- `ci.yml` has one matrix job (`ubuntu-latest`, `windows-latest`; macOS isn't a target, ADR 0009). Linux-only steps (apt packages,
  format and cleanup checks, `xvfb-run`, Playwright `--with-deps`) carry `if: runner.os == 'Linux'`.
- `linux-docker.yml` holds the unchanged Docker job ("Linux tests in Docker"). It runs nightly (called from
  `nightly.yml`, also selectable as `job: linux-docker` there), on demand, and on PRs that change `docker/**`,
  `scripts/test-linux.*`, `global.json` or the workflow itself. It is not a required check.
- Both OSes stay required before a merge. No test layer is dropped: unit, integration, headless UI (with the Linux
  goldens), WebScript and smoke tests run natively on Linux on every PR, and in Docker every night.

## Consequences

- **Required check names change:** `ubuntu-latest (Docker)` no longer exists on PRs; the Linux check is now
  `ubuntu-latest`. The `main` ruleset must list `ubuntu-latest` and `windows-latest`.
- The runner image's package set can drift from the Docker image's. The nightly Docker job catches a test that passes
  natively but fails in the image (or the other way round) within a day, and the Linux goldens are compared in both.
- `apt-get update` on the runner occasionally takes longer when Ubuntu's mirrors are slow; that costs seconds to a
  minute, never the 1.5-minute disk cleanup.
- A Dockerfile change is still tested on its own PR, because `linux-docker.yml` triggers on it.
