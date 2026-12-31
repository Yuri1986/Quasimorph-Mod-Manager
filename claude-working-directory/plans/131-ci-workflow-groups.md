# 131 — CI workflow groups

Requested by the maintainer on 2026-12-05: group every workflow into a small set of groups, trim the rest. Approved groups
(maintainer, 2026-12-05): Build, Nightly, Release, Weekly security and health, Post-release verification, On-demand full
run. Hard requirements: every group covers Windows **and** Linux, and nothing costs money (public repository,
GitHub-hosted `ubuntu-latest` / `windows-latest` runners, free tools only). The new E2E scenarios S01–S20 of the
thread "Expand E2E scenarios on Windows and Linux" must be part of it (maintainer, 2026-12-05).

Timing: implemented after that E2E thread's pull requests merge, so its changes to `nightly.yml`,
`linux-confirmation.yml` and `package-tests.yml` aren't fought over. This plan is written first.

## Today (main at 79b94f6)

| File | Triggers | What it does | Typical time |
| --- | --- | --- | --- |
| `ci.yml` | every PR, push to main | build, format + cleanup (Linux), script tests, Workshop script version check, unit/integration/UI/WebScript/smoke tests; jobs `ubuntu-latest`, `windows-latest` (required checks) | ~6 min |
| `nightly.yml` | 03:00 UTC daily, 04:00 UTC Monday, manual with a `job` choice | `live` (both OSes), `e2e` (Windows, Appium, 10 flows incl. WebView2), calls `linux-docker`, `linux-confirmation`, `release` (dry run = packages); Monday `steam-markup-check` with its issue logic | ~7 min wall |
| `linux-docker.yml` | reusable, manual, PRs touching `docker/**` | the default tests inside `docker/linux-test.Dockerfile` | ~7 min |
| `linux-confirmation.yml` | reusable, manual, PRs touching Linux platform / E2E | Wine prefix, Heroic configs, fake game, trash, SteamCMD over AT-SPI (Linux E2E) | ~3 min |
| `release.yml` | tag `v*.*.*`, PRs touching release files, manual, reusable | version, publish + package + smoke per RID, calls `package-tests`, creates the release on a tag | ~8 min |
| `package-tests.yml` | reusable only | install, start, self-update, uninstall on Windows and Linux; distro matrix (Ubuntu, Debian, Fedora, Arch) | inside release |

Also listed in the Actions UI, with no file on main any more: "diag-cookie (temporary)" and "Velopack spike". They
are leftovers of deleted files; GitHub keeps listing a workflow while it has runs.

Gaps against the approved groups: no skip when main is unchanged, no failure issue for the nightly run, the release
does not run E2E on the tag commit, no CodeQL / vulnerable-package / link / licence check, nothing checks what users
download after a release, and E2E runs on Windows only (Linux has only the confirmation flows).

## Target layout

Entry points (what a person or an event starts) are thin. The work lives in reusable workflows, each defined once.

| File | Kind | Group | Contents |
| --- | --- | --- | --- |
| `build.yml` (was `ci.yml`) | entry + reusable | 1 Build | Unchanged job: matrix `ubuntu-latest`, `windows-latest`. Adds `workflow_call` so the full suite reuses it. |
| `full-suite.yml` | entry (manual, path-filtered PRs) + reusable | 6 On-demand, and the body of 2 and 3 | Calls `build.yml`, then in parallel: `live` (both OSes), `e2e.yml`, `linux-docker.yml`, `packages.yml` (dry run with self-update and distros). Input `live: true/false`. |
| `e2e.yml` | reusable | inside 6 | Job `windows`: Appium + NovaWindows, WebView2 over CDP, the shared scenarios. Job `linux`: Xvfb + AT-SPI, Wine prefix, Heroic configs, fake game, the shared scenarios. Merges today's `nightly.yml` `e2e` job and `linux-confirmation.yml`. |
| `linux-docker.yml` | reusable | inside 6 | Unchanged job; triggers trimmed to `workflow_call` only. |
| `packages.yml` | reusable | inside 3 and 6 | Version, publish + Velopack + smoke per RID, then the package life cycle on both OSes and the distro matrix. Merges `package-tests.yml` with the build half of `release.yml`. Inputs `version`, `update`, `distros`. Never creates a release. |
| `nightly.yml` | entry (schedule, manual) | 2 Nightly | Gate job, then calls `full-suite.yml`, then the tracking-issue job. |
| `release.yml` | entry (tag) | 3 Release | Calls `full-suite.yml` on the tag commit, then `packages.yml` with the tag's version, then creates the GitHub release, then calls `post-release.yml`. |
| `post-release.yml` | entry (manual with a tag) + reusable | 5 Post-release verification | Downloads the published assets and checks them on both OSes. |
| `health.yml` | entry (weekly, manual) | 4 Weekly security and health | CodeQL, vulnerable packages, licences, links, Steam markup check. |

Removed files: `ci.yml` (renamed), `linux-confirmation.yml` and `package-tests.yml` (merged). `nightly.yml` and
`release.yml` keep their names but lose their bodies.

Removed triggers: the path-filtered `pull_request` triggers of `linux-docker.yml`, `linux-confirmation.yml` and
`release.yml`, the `workflow_call` of `release.yml` (nightly called it for the package dry run), and nightly's `job`
choice (replaced by the full suite's inputs, see below).

### 1. Build (`build.yml`)

- Kept as it is: it already does exactly the group's job in about 6 minutes, under the 10-minute target.
- **Required checks are unaffected.** The ruleset matches the job names `ubuntu-latest` and `windows-latest`, not the
  file name; the matrix job keeps `name: ${{ matrix.os }}`. To be confirmed on the PR: the checks of the PR's own run
  must satisfy the ruleset. If they don't, the maintainer has to re-pick them in the ruleset (only they can).
- When the full suite calls it, the checks show as `Build / ubuntu-latest`; those are not the required ones and don't
  replace them.

### 2. Nightly (`nightly.yml`)

- `schedule: 0 3 * * *` (04:00 in Warsaw in winter, 05:00 in summer) and `workflow_dispatch` (`force: true` to run
  even when unchanged).
- **Gate job (`changed`)**: reads the head SHA of the last *successful* scheduled `nightly.yml` run through the Actions
  API (`actions: read`, the job's own token). Same SHA as `main` now: the run ends green with a notice "main unchanged
  since <run>", and nothing else starts. A failed last run never counts, so a red night is retried the next night
  even without new commits (flaky Steam, a runner hiccup).
- **Body**: `full-suite.yml` with `live: true`.
- **Tracking issue (`report`)**, scheduled runs only, `issues: write`: on failure, open the issue "Nightly run failed"
  (label `nightly`) or comment on the open one with the run link and the failed job names; on the next green run,
  close it with a link. One issue at a time, so red nights can't pile up unseen. GitHub notifies the repository owner
  of a new issue by default.
- **60-day rule**: GitHub disables scheduled workflows in a public repository after 60 days without repository
  activity (a commit, PR or issue activity counts) and only e-mails a warning. This applies to `nightly.yml` and
  `health.yml`. Re-enable with Actions → workflow → "Enable workflow". Not worked around on purpose: a keep-alive bot
  that commits would add noise to `main` and need write access. Written into `docs/releasing.md` and the PR.

### 3. Release (`release.yml`)

- Trigger: `push: tags: v*.*.*` only. Pull requests that touch packaging run the full suite (see 6) instead of a
  release dry run, which already contains the package dry run.
- Order: `full-suite` (tag commit, `live: true`, no dry run) → `packages` (tag version, with the local-feed self-update
  and distros: the feed is a local higher build, so a tag needs no second release) →
  `release` (checksums, `verify-release-assets.sh`, `gh release create`, unchanged) → `post-release`.
- The full suite runs on the tag commit itself, so a tag never relies on last night's run (the tag can be newer).
- About 15–20 minutes from tag to release instead of 8. Acceptable for a release; the maintainer can still re-run a single
  failed job in the UI.
- The release keeps being created by the workflow, never by hand (docs/releasing.md).

### 4. Weekly security and health (`health.yml`)

- `schedule: 0 4 * * 1` (Mondays) and `workflow_dispatch`. Each check opens or updates one issue per check on a
  scheduled failure and closes it when green (the same small script as nightly, parameterized by title).
- **CodeQL** (`github/codeql-action`, free for public repositories): languages `csharp` (build mode `manual`,
  `dotnet build QMM.slnx` on `windows-latest`, where every Windows-only project builds) and `actions` (the workflows
  themselves: injection through `${{ }}`, unpinned permissions). Results go to the Security tab (`security-events:
  write`). Linux coverage for C#: one CodeQL database covers all source files, including `Linux/` folders, because they
  are compiled on every OS; a second Linux database would cost time and find the same.
- **Vulnerable packages**: `dotnet list QMM.slnx package --vulnerable --include-transitive` on `ubuntu-latest` and
  `windows-latest` (restore can differ by RID), failing on any hit. Complements Dependabot, which already raises PRs
  for direct packages; this also reports transitive ones and lands in the tracking issue.
- **Licences**: `nuget-license` (Apache-2.0, `dotnet tool`) over the solution with an allow-list (MIT, Apache-2.0,
  BSD-2/3, MS-PL, ...). A package outside the list fails, because QMM is MIT and redistributes its dependencies in the
  single-file build. The allow-list lives in `.github/license-allowlist.json`.
- **Links**: `lycheeverse/lychee-action` (Apache-2.0/MIT) over `README.md`, `docs/**/*.md` and `CLAUDE.md`, with
  retries and an exclude list for Steam (rate-limits runners) and claude.ai.
- **Steam markup check**: moved from `nightly.yml` unchanged (issue on failure, 3-skips-in-a-row issue, auto-close).
  Its streak lookup changes from `nightly.yml` runs to `health.yml` runs.

### 5. Post-release verification (`post-release.yml`)

- Called by `release.yml` after the release is created, and runnable by hand with input `tag`. It can't use the
  `release: published` event: a release created with the workflow's `GITHUB_TOKEN` does not start other workflows.
- `gh release download <tag>`, then `sha256sum -c SHA256SUMS.txt` against the downloaded files, then
  `verify-release-assets.sh` (names as users see them).
- Windows: `Setup.exe --silent`, start, `--version`, install kind; uninstall keeps `<AppData>`. Linux: AppImage and
  tar.gz start, `--version`, install kind.
- Real feed (as built): the previous release (previous pre-release for an RC tag, previous stable for a stable tag,
  `scripts/ci/previous-release.sh`) is installed and started with `--app-data`; it must log "QMM <new> is available"
  from the real GitHub, and the new release must log "is up to date" (test `Packaging/WhenCheckingGitHubForUpdates`,
  Category PostRelease). Only logs are read, because older releases have other controls (rc.1 predates the UI
  redesign) and no `--update-feed`. Applying an update stays covered by the local-feed package test on the same files.
- The first release of its kind skips the previous-release step.
- A failure opens an issue "Release <tag> failed post-release verification": the release already exists, so the
  remedy is a new RC, never deleting the published release (v* tag ruleset forbids it anyway).

### 6. On-demand full run (`full-suite.yml`)

- `workflow_dispatch` with inputs `live` (default true) and `ref` left to the UI's branch picker: Actions → "Full
  suite" → choose the branch → Run. Lets a risky PR get E2E and packages before merge.
- `pull_request` with `paths:` for the files whose breakage only the full suite sees:
  `.github/workflows/**`, `docker/**`, `tests/QMM.Tests.E2E/**`, `src/QMM.Platform/**`, `src/QMM.App/SelfUpdate/**`,
  `scripts/package-tests/**`, `scripts/linux-confirmation/**`, `scripts/verify-release-assets.sh`, `global.json`.
  `live: false` on PRs (no Live tests, so a Steam outage can't block a PR). Not a required check. This replaces the
  three path-filtered triggers removed above with one list, and matches the E2E thread's "run on PRs touching
  E2E/Platform/workflows".
- `concurrency: full-suite-${{ github.ref }}`, cancel in progress on PRs only.

## New E2E scenarios in the groups

The E2E thread is porting all flows to 20 shared scenarios (S01–S20) over one driver interface, running on Windows
(Appium/NovaWindows) and on Linux (AT-SPI on Ubuntu 24.04), plus a 4-distro launch smoke. Placement:

| Scenarios | Where | OS |
| --- | --- | --- |
| S01–S19 (shared journeys, offline and network) | `e2e.yml` → full suite (nightly, release, on-demand, PRs by path) | Windows + Linux |
| Linux-only confirmation flows (Wine prefix, Heroic layouts, guard under Wine, trash, SteamCMD) | `e2e.yml` job `linux` | Linux |
| WebView2 checks (issues #22, #23) | `e2e.yml` job `windows` | Windows (WebView2 is Windows-only) |
| S20 refuse self-update, and the package life cycle | `packages.yml` | Windows + Linux |
| Distro launch smoke (Ubuntu, Debian, Fedora, Arch) | `packages.yml` job `distros` | Linux |
| Real-feed self-update from the previous release | `post-release.yml` | Windows + Linux |

Filters agreed with the E2E thread (2026-12-05). `LinuxConfirmation` goes away: shared scenarios carry `E2E` (plus
`Steam` or `GitHub` when they need the real service), Windows-only flows add `Windows` (the WebView2 flows, also
`WebView2`), Linux-only flows add `Linux`, package flows keep `Package`.

- `e2e.yml` job `windows`: `/*/*/*/*[(Category=E2E)&(Category!=Package)&(Category!=Linux)]`, env
  `QMM_E2E_MACHINE_SETUP=1` (lets S01 write GOG's HKLM key and LocalLow; refused without it on a dev machine), plus the
  Appium and WebView2 setup of today's nightly `e2e` job.
- `e2e.yml` job `linux`: `/*/*/*/*[(Category=E2E)&(Category!=Package)&(Category!=Windows)]`, today's
  `linux-confirmation.yml` setup plus `xdg-desktop-portal-gtk` (GTK file chooser for the import scenarios).
- `--minimum-expected-tests` grows with each E2E PR (about 13/11 after its PR 1, about 25 per OS after PR 3); the
  values come from main when this is implemented.
- The no-network scenario (per-process `HTTPS_PROXY`) and `--github-api` (fake server inside the test process) need
  nothing from the workflows.

## Docs updated in the same PR

- `CLAUDE.md` folder tree line for `.github/workflows/` and the "Cross-platform testing" / "UI testing" mentions of
  `ci.yml`, `linux-docker.yml`, `nightly.yml`.
- `docs/spec.md` "Release pipeline" (dry run now comes from the full suite; post-release verification), and the
  acceptance-test paragraph naming `linux-confirmation.yml`.
- `docs/releasing.md`: the new tag-to-release sequence, post-release verification, the 60-day rule.
- ADR 0008 (native Linux CI) and ADR 0010 (AT-SPI) file names; new ADR 0011 "CI workflow groups".
- Code comments in `tests/QMM.Tests.E2E/Support/**` that name the old workflow files.

## Verification

- The PR's own runs: `build.yml` (required checks green and accepted by the ruleset) and `full-suite.yml` (triggered
  by its `.github/workflows/**` path) must both pass on both OSes.
- `nightly.yml`, `health.yml` and `post-release.yml` run by hand from the branch: nightly with `force`, health once,
  post-release against the latest existing RC tag if one exists (read-only: it downloads and installs on the runner).
- `release.yml` can't be tried without a tag. Its jobs are the same reusable workflows the full suite runs; the only
  new wiring is checked with `actionlint` (free) in the PR and on the next RC.
- `actionlint` over every workflow before pushing.

## Cost

All runners are GitHub-hosted standard runners, free for a public repository. CodeQL, lychee, nuget-license, Appium,
NovaWindows, Playwright and Docker images are free and open source. No paid service, no larger runners, no
self-hosted runner. Artifact storage stays within the free quota (retention 7 days for test results, the default 90
for release dry-run assets is cut to 14).

## Open points for the maintainer

- Required checks: if the ruleset turns out to bind to the workflow file, the rename `ci.yml` → `build.yml` needs a
  ruleset edit by the maintainer, or the file keeps its old name.
- The leftover "diag-cookie (temporary)" and "Velopack spike" entries disappear only when their old runs are deleted.
  Deleting runs is permanent, so it's left to the maintainer (or done on their word).
