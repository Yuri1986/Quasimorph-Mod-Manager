# 0011 — CI workflow groups

- Date: 2026-12-05
- Status: groups approved by the maintainer on 2026-12-05 (plan 131); accepted when the maintainer merges it
- Amends: ADR 0005, 0008 and 0010 (where their jobs live)
- Amended by: ADR 0013 (group 2, Nightly, also publishes the developer build; groups 2 and 4 test the newest
  published release); ADR 0015 (group 6's pull request trigger depends on the type of change); ADR 0017 (group 4
  runs daily; a watchdog notices missing scheduled runs); ADR 0023 (`codeql.yml` scans main and pull requests; group 4
  scans the newest release only)

## Context

By December 2026 the workflows had grown one feature at a time: `ci.yml`, `nightly.yml` with a job picker,
`linux-docker.yml`, `linux-confirmation.yml` and `release.yml` each had their own pull request path filters, the
nightly run called the release workflow for its package dry run, and the Windows E2E job lived inside `nightly.yml`
while its Linux twin had a file of its own. A release didn't run E2E on the tagged commit, nothing reported a red
nightly run, nothing scanned for vulnerable packages, and nothing checked the files users download after a release.

Requirements (maintainer): every group covers Windows and Linux, and nothing costs money (public repository,
GitHub-hosted runners, free and open-source tools only).

## Decision

Six groups, each one entry workflow; the work itself lives in reusable workflows defined once.

| Group | Entry | Runs |
| --- | --- | --- |
| 1 Build | `build.yml`: every PR and push to main | build, format and cleanup checks, script tests, every default test; jobs `ubuntu-latest` and `windows-latest` are the required checks |
| 2 Nightly | `nightly.yml`: every night (external scheduler, ADR 0012), manual | the full suite on main, every night, also when main is unchanged (Steam, SteamCMD and GitHub can change; 2026-12-11); one "Nightly run failed" issue opened, updated and closed automatically |
| 3 Release | `release.yml`: tag `v*.*.*` | the full suite on the tag commit, the tagged assets and their package tests, the release, then post-release verification |
| 4 Security and health (weekly until ADR 0017) | `health.yml`: every day (external scheduler, ADR 0012; daily since ADR 0017), manual | CodeQL (C#, JavaScript, workflows) on the newest release (main moved to `codeql.yml`, ADR 0023), with a check for alerts fixed on main but still in that release, vulnerable NuGet packages on both OSes, licences of shipped packages against `.github/license-allowlist.json`, links in the docs (lychee, `.lycheeignore`), the Steam markup check; one issue per failing check |
| 5 Post-release verification | `post-release.yml`: called by the release, manual for any tag | downloads the published assets: checksums and names, install, start, uninstall, and the real GitHub update feed from the previous release |
| 6 On-demand full run | `full-suite.yml`: manual on any branch, and PRs touching workflows, Docker, packaging, self-update, platform or E2E code (since ADR 0015: every PR, E2E unless docs only, the dry run and Docker only for packaging, platform or Docker changes; its `full-suite` job is a required check) | build, Live tests (not on PRs), `e2e.yml` (Windows + Linux), `linux-docker.yml`, `packages.yml` (dry run) |

Reusable only: `e2e.yml` (the shared scenarios on Windows over Appium and on Linux over AT-SPI), `packages.yml`
(build, package and package-test every asset; never creates a release) and `linux-docker.yml`.

- **Removed:** `ci.yml` (renamed `build.yml`, job names kept), `linux-confirmation.yml` (now `e2e.yml`'s Linux job),
  `package-tests.yml` (now part of `packages.yml`), the release workflow's dry-run triggers (PRs, manual,
  `workflow_call`; the full suite runs the dry run), nightly's job picker, and the separate path filters of the
  Docker, Linux confirmation and release workflows (one list in `full-suite.yml`).
- **Post-release verification is called, not triggered:** a release created with the workflow's `GITHUB_TOKEN` starts
  no other workflow, so `release.yml` calls `post-release.yml` after creating it.
- **The real feed is checked through logs:** the previous release's installed copy is started with `--app-data` and
  must log "QMM <new version> is available"; the new release's copy must log "is up to date". Clicking through an
  older release's window would break whenever its controls differ from today's.
- **Real tags run the self-update package test too:** the feed is a local higher build, so no second release is
  needed (the earlier skip assumed one was).

## Consequences

- A tag takes about 20 to 40 minutes to become a release instead of about 8, mostly the E2E jobs. Re-running one failed
  job is possible from the run page.
- Required checks keep their names (`ubuntu-latest`, `windows-latest`); the main ruleset needs no change. (ADR 0015
  adds `full-suite`.)
- How the nightly and weekly runs start is amended by ADR 0012 (an external scheduler instead of GitHub's cron, which
  also removes the 60-day disable).
- Workflows that exist only on a branch can't be started by hand until they are on main; a change to them is tested
  through the full suite's pull request trigger.
