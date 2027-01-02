# 0023 — CodeQL through GitHub's default setup

- Date: 2027-01-02
- Status: asked for by the maintainer (2027-01-02); accepted when the maintainer merges it
- Amends: ADR 0011 (CodeQL leaves group 4, Health), ADR 0013 (no CodeQL scan of a release)

## Context

Health ran CodeQL from its own jobs every day: C# (with a Windows build), JavaScript and the workflows, on `main` and
on the newest stable release or release candidate, plus a check for alerts fixed on `main` but still in that release.
Pull requests were not scanned. The maintainer wants GitHub's CodeQL default setup to be all the CodeQL this repository
needs. The two can't run side by side: while default setup is on, GitHub
[rejects CodeQL results](https://docs.github.com/en/code-security/code-scanning/troubleshooting-sarif-uploads/default-setup-enabled)
that come from anywhere else.

## Decision

- **Default setup does the scanning.** It is a repository setting (Settings → Advanced Security → CodeQL analysis), not a
  file. GitHub [runs it](https://docs.github.com/en/code-security/concepts/code-scanning/setup-types) on every push to
  `main`, on pull requests against `main` (not from forks) and weekly. It analyses C# without building it.
- **Health has no CodeQL job.** The scan, the "CodeQL fixes not yet released" check, their two tracking issues and the
  `--no-dev` option of `scripts/ci/latest-release.sh`, which only they used, are removed. The other checks are unchanged.

## Consequences

- Pull requests are scanned before they merge. The result isn't a required check of the main ruleset, so it doesn't
  block a merge or auto-merge unless the maintainer adds a code scanning rule.
- Releases are not scanned. A flaw fixed on `main` but still in the newest release is no longer reported, and neither
  is a newly added query that finds something only in a release.
- No Health issue reports a failed CodeQL analysis; its status is on the Security tab.
- Turning default setup off leaves the repository without CodeQL until a workflow for it is added again.
