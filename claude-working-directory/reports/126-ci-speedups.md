# 126 — CI speed-ups (F26): report

2026-11-29 · plan: `plans/126-ci-speedups.md` · ADR 0008

## Result

Linux PR tests run natively on `ubuntu-latest`; the Docker job moved to `linux-docker.yml` (nightly, on demand, and on
PRs that change the image). Linux and Windows stay required (macOS was dropped from the product); no test layer was dropped.

## Timings (wall clock per job, from the GitHub API)

| Job | Before (run 46311987561, warm caches) | After, first run (46316685454, cold Linux caches) | After, warm caches |
| --- | --- | --- | --- |
| Linux | 6:04 (`ubuntu-latest (Docker)`) | 4:27 (`ubuntu-latest`) | 3:39 (run 46317644420) |
| Windows | 2:30 | 2:54 | 2:44 |
| macOS | 2:05 | 1:39 | — (removed from CI, PR #13) |
| Whole PR run | ~6:05 | ~4:30 | 3:44 |

Linux steps after the change (first run): apt packages 0:13, restore 0:16 (cold cache), build 0:40 (was 1:06 with
`-m:2` in the container), format check 0:57, cleanup 0:51, Playwright 0:18 (cold download), tests 0:43, cache saves
0:19. Warm run: apt 0:26, restore 0:10, build 0:37, format 0:41, cleanup 0:34, Playwright (system libraries via
`--with-deps`) 0:17, tests 0:29. Gone: disk cleanup 1:34, buildx and image 0:46, container start 0:13.

The Docker job itself still takes about 6 minutes (run 46316685454's sibling, 46316685492, green), now off the PR's
critical path.

## Tests

- PR CI: 990 tests on Linux, 987 passed, 3 skipped (Windows-only registry tests, as before); the Linux goldens match
  natively as well as in Docker.
- `linux-docker.yml` triggered by this PR (it changes the workflow): green.

## Remaining cost and ideas (not done)

- The two format steps now take 1:48 of the Linux job's ~4 minutes. They are near-identical: `--verify-no-changes`,
  then a real run plus `git diff --exit-code`. Keeping only the second (it shows the exact diff) would save about
  50 s, but CLAUDE.md names both, so that needs Jerzy's decision.
- Running format in a separate parallel job would take it off the critical path, but adds a new required check.
- Windows' NuGet cache restore (0:33–0:40) is now its largest step.

## Ruleset

The required Linux check is renamed from `ubuntu-latest (Docker)` to `ubuntu-latest`. The `main` ruleset needs
`ubuntu-latest` and `windows-latest` (macOS is dropped from the product, PR #13).
