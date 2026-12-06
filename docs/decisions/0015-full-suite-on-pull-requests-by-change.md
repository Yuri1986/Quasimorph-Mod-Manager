# 0015 — Full suite on pull requests by type of change

- Date: 2026-12-06
- Status: approved by Jerzy on 2026-12-06 (project thread "Add more tests to the PR workflow"); accepted when Jerzy
  merges it
- Amends: ADR 0011 (group 6, the full suite's pull request trigger)

## Context

Under ADR 0011 a pull request ran the build group (`build.yml`) and, only when it touched a fixed list of paths
(workflows, Docker, packaging, self-update, platform or E2E code), the full suite without Live tests: E2E, the Docker
image and the release dry run with its package tests. A change to a view, a view model or a Core service therefore
reached a real window for the first time in the nightly run, after it had merged. Jerzy wanted more tests on pull
requests, without publishing anything from them (publishing developer builds stays the nightly run's job, ADR 0013).

## Decision

The full suite's pull request trigger depends on the type of change:

| Pull request changes | Runs beyond `build.yml` |
| --- | --- |
| Only docs: `**.md`, `docs/**`, `claude-working-directory/**`, `.claude/**`, `.github/ISSUE_TEMPLATE/**`, `.lycheeignore`, `LICENSE` | nothing (the full suite doesn't start; its `paths-ignore`) |
| Anything else (code under `src/`, tests, workflows, scripts, build files) | E2E on Windows and Linux (`e2e.yml`) |
| Also packaging, installer, release scripts, self-update, platform code, the Docker image, the SDK pin or package versions | E2E, the release dry run with its package tests (`packages.yml`) and the Docker image (`linux-docker.yml`) |

- The third row's paths are in `scripts/ci/pr-test-scope.sh` (tested by `scripts/tests/pr-test-scope.test.sh`); the
  full suite's `Scope` job runs it on the files the pull request's merge commit changes.
- **Live tests never run on pull requests.** They depend on Steam and GitHub being up and within their rate limits, and
  a pull request can't fix either.
- **No new required checks.** The main ruleset still requires only `ubuntu-latest` and `windows-latest`. E2E still
  fails now and then (the WebView2 queue timeout), and a required flaky check would block auto-merge on every pull
  request. Under Jerzy's draft rule (2026-12-06) a pull request that needs these runs is opened as a draft and marked
  ready once they pass.
- Nothing is published from a pull request: the dry run's version is `0.0.1-dryrun.<run number>` and its assets stay
  workflow artifacts.

## Consequences

- Most pull requests wait about 10 to 15 minutes for E2E (about 6 minutes per system when last measured, run in
  parallel) instead of about 5 for the build group, and those that touch packaging or platform code 20 to 40 minutes.
  The required checks still finish first, so a docs or emergency fix isn't slowed down.
- More pull requests are drafts until the full suite is green.
- Costs nothing extra: the repository is public, so GitHub-hosted runner minutes are free.
- A new top-level folder that holds only docs needs adding to the `paths-ignore` list, or its pull requests run E2E
  needlessly. A new folder of packaging code needs adding to `pr-test-scope.sh`, or its pull requests skip the package
  tests until the nightly run.
