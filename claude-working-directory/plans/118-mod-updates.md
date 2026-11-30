# 118 — Mod updates and startup sequence (F18)

2026-11-30 · requested by Jerzy · brief: `plans/001-features.md`, F18 · spec: "Startup sequence", "Mod updates"

## Goal

Check installed Workshop and GitHub mods for newer versions, show them in a startup dialog and in the library, update
them (one, ticked, or all), give Workshop mods with an unknown baseline a Sync, and run the startup steps in order
without blocking the window.

## Design

**Core (`QMM.Core`)**

- `Workshop/Services/WorkshopItemsInstaller` (`IWorkshopItemsInstaller`): the SteamCMD batch download plus per-item
  install, taken out of `DownloadQueueRunner` so the queue, Update and Sync share it. It yields one
  `WorkshopInstallOutcome` per item.
- `GitHub/Services/GitHubReleaseInstaller` (`IGitHubReleaseInstaller`): the per-entry release download and install,
  taken out of `GitHubQueueRunner` for the same reason.
- `ModUpdates/`:
  - `ModVersionComparer` (`IModVersionComparer`): Workshop is outdated when `time_updated` is later than the stored
    baseline; GitHub when the tag differs **and** the release was published later (or the stored date is unknown).
  - `ModUpdateChecker` (`IModUpdateChecker`): Workshop details in one batched call (unknown baselines skipped,
    removed items marked Removed from Workshop); GitHub latest release per `owner/repo` + prerelease flag, pinned
    mods skipped, 404 marks Release missing. On a rate limit the menu checks ask through `IGitHubRateLimitPrompt`
    (Wait (mm:ss) / Stop now); the startup check and Stop now end the remaining GitHub checks. Errors are collected,
    never thrown.
  - `ModUpdater` (`IModUpdater`): reinstalls through the two installers. Workshop details are read again for this
    run, and a failure there means no reinstall (so a baseline is never written from stale data).
  - `ModUpdateStatusCache` (singleton, memory only): the last check's remote versions, with a `Changed` event.
- `Library/Services/ModStatusResolver`: Disabled → Pinned → Unknown baseline → last check (Removed from Workshop /
  Release missing / Update available / Up to date) → Not updatable.
- Guard: `Operation.SyncUnknown` now reinstalls, so it needs SteamCMD and a closed game (catalogue + spec table).

**App (`QMM.App`)**

- `ModUpdates/Services/ModUpdateWorkflow` (singleton): check on startup (quiet: failures become a status-bar note,
  removed after a later successful check), Check for mod updates (loud: errors in a dialog, "All mods are up to date."
  otherwise), Update all (check, then update everything found, no dialog), Update (row), Sync (row), Sync all unknown
  (confirmed first). Only one of these runs at a time. Every command goes through `IOperationGuard`.
- `ModUpdatesDialogViewModel` + view: the startup dialog, a ticked list with source, installed and updated dates and a
  change-notes link; Update selected / Update all / Not now.
- `ModUpdatesViewModel` (singleton): the menu commands, busy state and progress text shown in the status bar.
- Library rows: Update and Sync buttons in the status column and in the context menu.
- `Startup/Services/StartupSequence` (`IStartupSequence`): first-run check → self-update hook
  (`IStartupSelfUpdateCheck`, a no-op until F22; returning true stops the sequence) → mod update check. The two checks
  follow `CheckQmmUpdatesOnStartup` and `CheckModUpdatesOnStartup`. `App` starts it without awaiting.

## Tests

Unit: version comparison, checker (Workshop, GitHub), updater (acceptance tests 7 and 17), workflow (startup and menu
commands), dialog selection, startup sequence steps, status resolution, row buttons. Integration: GitHub acceptance
test 25 (update by tag and date) and 28 (pinned). Headless UI: ticking items in the update dialog; library and empty
main window goldens regenerated (status column 190 px).

## Out of scope

QMM's own update (F22, uses the hook); the Windows acceptance run (F27).
