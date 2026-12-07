# 0017 — Health runs daily, and a watchdog notices missing scheduled runs

- Date: 2026-12-07
- Status: decided by Jerzy on 2026-12-07; accepted when Jerzy merges it
- Amends: ADR 0011 (group 4 runs every day), ADR 0012 (the scheduler is Zeplo; missing runs are noticed)

## Context

The first night with the external scheduler (2026-12-07) started neither workflow. The Nightly schedule called a
misspelt URL and got 404 three times. The Health schedule never fired: its "Next run" stayed at the time that had
passed, and the scheduler's documentation says nothing about missed runs. Nothing in GitHub showed either problem,
because a run that never starts can't open its own "failed" issue, and the scheduler's failure alert covers only a
call that fails, not one that is never made.

## Decision

- **Health runs every day** (Zeplo cron `23 4 * * *`), like Nightly, instead of on Mondays. The workflow is named
  "Health", its scheduled runs "Health (scheduled)", and its issues start with "Health:". A broken scheduler, a new
  vulnerable package or a Steam markup change is seen within a day; the extra runs cost nothing on a public repository.
  The Steam markup skip issue now opens after 3 skipped runs in a row (3 days) instead of 3 weeks.
- **Watchdog** (`watchdog.yml`, `scripts/ci/scheduled-watchdog.sh`): when Nightly or Health has had no run named
  "<Name> (scheduled)" in the last 48 hours, it opens one issue per workflow ("Nightly (scheduled): no run for 48
  hours"), doesn't comment on it again while it stays open, and closes it on the first check that finds a scheduled run.
  Any run counts, green or red: a run that started proves the scheduler works, and a red one has its own issue.
- The watchdog runs on GitHub's cron every 6 hours and after every push to main. GitHub's cron is unreliable for the
  nightly runs themselves (ADR 0012), but it doesn't depend on the scheduler being watched, and a check that starts
  hours late or is dropped once still finds a 48-hour gap the same day. The push trigger adds checks on busy days.
- **Scheduler:** Zeplo (free plan: 5 schedules, 500 requests a month; two daily calls use about 60) instead of
  cron-job.org, chosen by Jerzy on 2026-12-06. Setup: `docs/releasing.md`.

## Consequences

- A missing scheduled run is reported within about 54 hours at the latest (48 hours plus one 6-hour check interval),
  usually sooner.
- GitHub disables a workflow's cron after 60 days without repository activity; the watchdog's push trigger keeps
  working, and re-enabling the cron is one click under Actions.
- Before the first scheduled run of a workflow, the watchdog opens its issue at once; the next scheduled run closes it.
