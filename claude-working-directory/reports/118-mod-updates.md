# 118 — Mod updates and startup sequence (F18): report

2026-11-30 · plan: `plans/118-mod-updates.md`

## Result

F18 is implemented as planned. Main (F20, F24) is merged in.

## Verified where

- Cloud container (Linux, .NET 10 SDK image): build with zero warnings, `dotnet format --verify-no-changes --severity
  info`, unit 1292/1292, integration 60 passed (5 Live skipped), headless UI 53/53.
- GitHub Actions: PR CI (ubuntu-latest, windows-latest).

## Decisions that change the spec

- **Sync unknown baseline reinstalls**, so `SyncUnknown` needs SteamCMD and a closed game (guard table updated).
- **GitHub outdated** = tag differs and the release was published later than the stored date (or that date is
  unknown). Acceptance test 25 now edits both `publishedAt` and the tag.
- **Workshop details failure during Update or Sync** = no reinstall, reported as a failure.
- **GitHub rate limit** (changed after Jerzy's review): the menu checks show a prompt with **Wait (mm:ss)**, counting down to the reset, and **Stop now**. Wait goes on with the remaining GitHub mods after the reset; Stop now stops them and reports the limit once. The quiet startup check doesn't ask and stops, as before. `GitHubRateLimitDialogViewModel` counts down on an injected `TimeProvider` (tests use `FakeTimeProvider`, new test package `Microsoft.Extensions.TimeProvider.Testing`, MIT).
- **Update all** checks first and updates everything found without showing the dialog.
- **Sync all unknown** asks for confirmation first.
- The trust notice is not shown again when updating an already installed GitHub mod.
- Update statuses live in memory only; a restart shows them again after the startup check.

## Open items

- Real asset name of the test-25 repository: the live test `ForAcceptanceTestRepository` now asserts it equals the
  fixture's `QM_SortToTabs.zip`; the nightly Live job confirms it (the cloud session can't reach that repository).
- Manual acceptance tests 7, 16, 17, 18 and 25 on Windows belong to F27.
