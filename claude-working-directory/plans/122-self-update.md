# 122 — QMM self-update (F22)

2026-11-30 · requested by the maintainer · brief: `plans/001-features.md`, F22 · spec: "QMM self-update", "Startup sequence" ·
ADR 0007 · F28 report (`reports/128-velopack.md`)

## Goal

QMM updates itself through Velopack when Velopack installed it, and tells users of any other copy that a new version
exists (notify only). Startup step 2 and Help → Check for QMM updates use the same check and prompt.

## Design

**Core (`QMM.Core`)**

- `Versioning/Services/SemanticVersionComparer` (`ISemanticVersionComparer`): SemVer 2.0 precedence, a leading `v`
  and `+build` metadata ignored. Unparsable versions don't compare.
- `GitHub/Models/GitHubRelease`: gains `Body` (the release notes), an init property so existing callers don't change.
- `SelfUpdate/`:
  - `ISelfUpdateService`: `CheckAsync(includePrereleases)` → `SelfUpdateCheckResult` (an offer, up to date, or a
    failure message; never throws for network problems), and `UpdateAsync(offer, progress)` → `SelfUpdateOutcome`
    (`Restarting` or `ReleasePageOpened`). One contract, two behaviours, so both implementations honour it (Liskov).
  - `SelfUpdateOffer` (current, new version, notes, release page, `UpdatesInPlace`).
  - `NotifyOnlySelfUpdateService`: `IGitHubReleaseClient` on `ProductInfo.UpdateRepository` (latest, or the newest
    non-draft with pre-releases), compared with `IVersionProvider`; "Update now" opens the release page through
    `IShellLauncher`. It has no file-system dependency at all.

**App (`QMM.App`, which already references Velopack)**

- `SelfUpdate/Abstractions/IVelopackUpdateManager` + `Services/VelopackUpdateManager`: the thin adapter over
  `UpdateManager` + `GithubSource(repoUrl, token, prerelease)` (a new manager per call, so the pre-release setting
  counts at once). `IsInstalled` is computed once (singleton).
- `SelfUpdate/Services/VelopackSelfUpdateService`: check (a downgrade is never offered), download with progress and
  cancellation, then `WaitExitThenApplyUpdates(restart: true)`; the workflow then shuts QMM down normally, so logs
  flush and the container is disposed.
- Install kind chosen in the composition root (`AddQmmAppSelfUpdate`): `IVelopackUpdateManager.IsInstalled` picks the
  Velopack service, otherwise notify-only.
- `SelfUpdate/ViewModels/SelfUpdateDialogViewModel` + view: "QMM <new> is available (you have <current>)", the
  notes, "Update now" / "Later"; manual copies get a line that Update now opens the release page. Update now is
  disabled with a tooltip while `IOperationTracker` is busy (live). After Update now: progress bar + Cancel; errors
  stay in the dialog so the user can retry or close.
- `SelfUpdate/Services/SelfUpdateWorkflow` (singleton): implements `IStartupSelfUpdateCheck` (quiet: log + status
  note "Couldn't check for QMM updates: ...", removed by a later good check) and `ISelfUpdateWorkflow.CheckAsync`
  (loud: error dialog, or "You're on the latest version (<current>)"). One check at a time. Restarting →
  `IApplicationLifetimeService.Shutdown()` and the startup sequence stops.
- "Updated to <version>": `Program` passes `VelopackApp.OnRestarted`'s version into `StartupOptions.UpdatedToVersion`;
  `UpdatedToNotice` shows it once as a message before step 2 (whatever the startup switches say).
- Help → Check for QMM updates replaces the `UnavailableCommand` stub; the placeholder `NoStartupSelfUpdateCheck` is
  removed.

## Tests

- Unit: version comparison; notify-only check (newer / same / older / pre-release switch / rate limit / bad tag)
  and update (opens the page, nothing else); Velopack service (no update, downgrade, download progress, apply,
  cancellation, failure); install-kind selection through the container; workflow (quiet vs loud failures, note
  removal, up to date message, Later, restart shuts down, single run); dialog view model (guard blocking, progress,
  cancel, error); startup "Updated to" notice; Help menu command.
- Headless UI: the dialog shows version, notes and buttons, and Update now is disabled while an operation runs.
- Manual: acceptance test 19 needs real `v0.1.0` / `v0.1.1` releases. Ask the maintainer before tagging.

## Docs

Spec "QMM self-update" and "Startup sequence" updated; F22 ticked, F18/F19/F20/F24 marked merged in the plan index.
