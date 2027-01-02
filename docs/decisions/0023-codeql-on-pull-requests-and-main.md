# 0023 — CodeQL on pull requests and on every merge to main

- Date: 2027-01-02
- Status: asked for by the maintainer (2027-01-02); accepted when the maintainer merges it
- Amends: ADR 0011 (group 4 no longer scans `main`), ADR 0013 (which workflow scans what)

## Context

Health scanned `main` and the newest stable release or release candidate once a day. A flaw in a pull request was found
only after it was merged, up to a day later. GitHub's CodeQL default setup scans pull requests and pushes, and was
tried on 2027-01-02, but it doesn't scan releases and GitHub
[rejects CodeQL results](https://docs.github.com/en/code-security/code-scanning/troubleshooting-sarif-uploads/default-setup-enabled)
from workflows while it is on. The maintainer chose to keep the workflows and add the missing scans.

## Decision

- **`codeql.yml`** scans C# (built on Windows), JavaScript and the workflows on every pull request, on every push to
  `main`, and daily on `main` through GitHub's cron, because new queries can find something in unchanged code.
- **Every pull request, docs only included.** The code scanning rule in the main ruleset waits for results on each one.
- **Health scans only the release**, and keeps the "CodeQL fixes not yet released" check. GitHub keeps the results of
  each workflow apart, so with two workflows scanning `main` an alert fixed by a merge would stay open until Health's
  next run.
- A scan of `main` that fails to run opens the issue "CodeQL scan of main failed", closed by the next green one.
- **Default setup stays off.** Turning it on also disabled the Health workflow, which then has to be enabled again.

## Consequences

- C# takes about 6 minutes on Windows, in parallel with the full suite, so a pull request doesn't take longer.
- The main ruleset requires the CodeQL results (since 2027-01-02, "Require code scanning results"): a new security alert
  of medium severity or higher, or another alert of level error, stops a merge and auto-merge. Nobody can bypass the
  ruleset, so when CodeQL itself can't run, pull requests wait until it is fixed or the maintainer removes the rule.
- The steps are in two workflows, because Health checks out the release's tag, which may not have a shared action yet.
