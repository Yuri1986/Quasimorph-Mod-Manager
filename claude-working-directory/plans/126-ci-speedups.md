# 126 — CI speed-ups (F26)

2026-11-29 · requested by the maintainer · brief: `plans/001-features.md`, F26

## Goal

Shorter PR feedback now that the repository is public, keeping all three OSes required and every test layer, at no
GitHub cost.

## Measured before (run 46311987561, F16 PR, all cache hits)

| Job | Total | Largest steps |
| --- | --- | --- |
| ubuntu-latest (Docker) | 6:04 | free disk 1:34, image build 0:39 (+ buildx 0:07), build 1:06 (`-m:2`), format 0:42, cleanup 0:40, tests 0:35 |
| windows-latest | 2:30 | NuGet cache 0:33, build 0:35, tests 0:34 |
| macos-latest | 2:05 | build 0:33, tests 0:40 |

Linux is the critical path; its Docker overhead (disk, buildx, image, container) is about 2.5 minutes.

## Decisions

- Native Linux on PRs, Docker job nightly and on image changes (ADR 0008). GHCR rejected: the pull and disk cleanup
  remain.
- One matrix job in `ci.yml` instead of two jobs, so Linux shares the Windows/macOS steps; Linux-only steps are gated
  by `runner.os`.
- Keep both format steps (`--verify-no-changes`, and cleanup + `git diff`), because CLAUDE.md names both.
- `linux-docker.yml` is reusable (`workflow_call`), so the nightly and PR triggers share one job definition.

## Tests

The workflows are the change: the PR's own CI run (native Linux) and the `linux-docker.yml` run it triggers (the PR
changes that file) are the test. Timings go in the report.
