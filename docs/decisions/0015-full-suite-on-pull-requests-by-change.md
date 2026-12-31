# 0015 — Full suite on pull requests by type of change

- Date: 2026-12-06
- Status: approved by the maintainer on 2026-12-06 (project thread "Add more tests to the PR workflow"), including making the
  result a required check; accepted when the maintainer merges it
- Amends: ADR 0011 (group 6, the full suite's pull request trigger)

## Context

Under ADR 0011 a pull request ran the build group (`build.yml`) and, only when it touched a fixed list of paths
(workflows, Docker, packaging, self-update, platform or E2E code), the full suite without Live tests: E2E, the Docker
image and the release dry run with its package tests. A change to a view, a view model or a Core service therefore
reached a real window for the first time in the nightly run, after it had merged. The maintainer wanted more tests on pull
requests, without publishing anything from them (publishing developer builds stays the nightly run's job, ADR 0013),
and wanted them required, so a failure blocks the merge and gets fixed rather than ignored.

## Decision

The full suite's pull request trigger depends on the type of change:

| Pull request changes | Runs beyond `build.yml` |
| --- | --- |
| Only docs: `**.md`, `docs/**`, `claude-working-directory/**`, `.claude/**`, `.github/ISSUE_TEMPLATE/**`, `.lycheeignore`, `LICENSE`, `.github/CODEOWNERS`, `.github/dependabot.yml` (ADR 0022) | nothing (the full suite starts, skips its test jobs and passes) |
| Anything else (code under `src/`, tests, workflows, scripts, build files) | E2E on Windows and Linux (`e2e.yml`) |
| Also packaging, installer, release scripts, self-update, platform code, the Docker image, the SDK pin or package versions | E2E, the release dry run with its package tests (`packages.yml`) and the Docker image (`linux-docker.yml`) |

- Both lists are in `scripts/ci/pr-test-scope.sh` (tested by `scripts/tests/pr-test-scope.test.sh`); the full
  suite's `Scope` job runs it on the files the pull request's merge commit changes. The workflow has no path filters:
  a required check whose workflow never starts stays "Expected" forever and blocks the merge.
- **Live tests never run on pull requests.** They depend on Steam and GitHub being up and within their rate limits, and
  a pull request can't fix either.
- **One new required check, `full-suite`.** The full suite's last job sums up the others: it passes when each passed
  or was skipped as not needed, and fails when one failed or was cancelled. The main ruleset requires it next to
  `ubuntu-latest` and `windows-latest`; the nested job names (`E2E / E2E on Windows (Appium)`, ...) stay out of the
  ruleset, so jobs can be renamed or added without touching it. A flaky E2E scenario now blocks merging; it is fixed,
  not skipped. Since the checks a pull request needs are all required, pull requests can auto-merge and aren't
  drafts under the maintainer's draft rule (2026-12-06).
- Nothing is published from a pull request: the dry run's version is `0.0.1-dryrun.<run number>` and its assets stay
  workflow artifacts.

## Consequences

- Most pull requests wait about 10 to 15 minutes for E2E (about 6 minutes per system when last measured, run in
  parallel) instead of about 5 for the build group, and those that touch packaging or platform code 20 to 40 minutes.
  A docs-only pull request still merges after about 5 minutes.
- With "require branches to be up to date" on, a pull request that falls behind `main` runs the full suite again
  after the update.
- Costs nothing extra: the repository is public, so GitHub-hosted runner minutes are free.
- A new top-level folder that holds only docs needs adding to the docs list in `pr-test-scope.sh`, or its pull
  requests run E2E needlessly. A new folder of packaging code needs adding to `pr-test-scope.sh`, or its pull requests skip the package
  tests until the nightly run.
