# 0012 — An external scheduler starts the nightly and weekly runs

- Date: 2026-12-06
- Status: decided by the maintainer on 2026-12-06 (drop GitHub's cron, start the runs from outside); accepted when the maintainer merges it
- Amends: ADR 0011 (groups 2 and 4: how they start)
- Amended by: ADR 0017 (Health runs daily; a watchdog notices missing scheduled runs; the scheduler is a self-hosted dispatcher)

## Context

`nightly.yml` (03:00 UTC) and `health.yml` (Mondays, 04:00 UTC) used GitHub's `schedule` trigger. From 2026-11-30 to
2026-12-06 the nightly runs started between 1 and 23 hours late, one day had none, and the run of 2026-12-06 had not
started more than five hours after its time. GitHub documents the trigger as best effort: runs "can be delayed during
periods of high loads", the start of every hour is such a time, and "some queued jobs may be dropped". Nothing in the
repository caused it (the workflow was active, on the default branch, valid, and the repository was busy). A red night
that never runs can't open the "Nightly run failed" issue, so the gap went unnoticed.

## Decision

- Neither workflow has a `schedule` trigger. Both have a `scheduled` boolean input. An external scheduler calls the
  `workflow_dispatch` REST API every night (Nightly) and every Monday (Weekly health) with `scheduled: true`, using a
  fine-grained token that only grants Actions read and write on this repository. Setup: `docs/releasing.md`.
- `run-name` names those runs "Nightly (scheduled)" and "Weekly health (scheduled)". Later runs find earlier scheduled
  runs by that name (`display_title`), because the Actions API can't filter runs by their inputs: the nightly skip when
  main is unchanged, and the weekly Steam markup skip streak.
- Everything that only a scheduled run did (skip an unchanged main, open, update and close the tracking issues) keys on
  `inputs.scheduled` instead of `github.event_name == 'schedule'`. A run started by hand behaves as before.
- Scheduler (since replaced by a self-hosted dispatcher, ADR 0017): cron-job.org (free, minute-accurate, custom method, headers and body, e-mail on failed calls). Considered:
  a Claude scheduled task (no token, but every run spends subscription usage and skips when it is used up), the
  Copilot cloud agent's automations (private repositories and paid plans only), a Cloudflare Worker (free, but one more
  account and script to maintain), and keeping GitHub's cron at an odd minute (reports from others show the same
  delays at any minute).

## Consequences

- The schedule lives outside the repository, in the scheduler's account. The times are in `docs/releasing.md`.
- The token expires; the scheduler then gets HTTP 401 and e-mails its owner. Renewing it is the yearly chore.
- Workflows started through `workflow_dispatch` aren't disabled after 60 days without activity, so that chore is gone.
- Anyone with the token can start, re-run or cancel this repository's workflows, nothing more; a leaked token is
  revoked under GitHub → Settings → Developer settings → Fine-grained tokens.
