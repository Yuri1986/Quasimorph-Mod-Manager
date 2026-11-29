# 107 — Operation guard (F07): report

2026-11-29 · plan: `plans/107-operation-guard.md`

## Result

Implemented as planned. Unit (546) and headless UI (15) tests pass on Linux locally; `dotnet format --verify-no-changes --severity info` and a cleanup run leave no diff; zero warnings. The golden screenshot is unchanged (markers are hidden with valid settings, and the menus are closed).

## Notes for later features

- **Guarding a command:** inject `IOperationGuard` and start with `if (await guard.EnsureAsync(Operation.X, ct) == GuardDecision.Refused) return;`. Don't validate settings or look for the game yourself. Wrap the work in `using var _ = tracker.Begin("Installing …");` (`IOperationTracker`).
- **New guarded item:** map it to an `Operation` (add one to the enum and the catalogue if none fits), expose `<Item>Marker` on its menu view model, and add the ⚠ icon/tooltip binding in `MainWindow.axaml`. `ForGuardedItems` fails if a Mods/Game command has neither a marker nor an entry in its unguarded list.
- **Replacing a stub:** also drop the `TargetNullValue='Coming in Fxx'` from the item's tooltip binding.
- **F08:** register the real Settings window as `ISettingsWindowOpener` (replacing `PlaceholderSettingsWindowOpener` in `AddQmmOperationGuard`). No refresh call is needed after saving: the monitor follows `IOptionsMonitor` changes.
- **F22:** check `IOperationTracker.IsBusy` before applying an update.

## Choices worth a second look

- Operations beyond the spec's nine (Add from Workshop, Check for mod updates, Sync unknown, Clean up mod list, Open mods/game data folder) are in the catalogue so every Mods/Game item has one gate. The table is in the spec's "Guard" section.
- Remove doesn't require the game data folder (acceptance test 2 lists only enable/disable, reorder, auto-sort and the load-failure panel); F10 must then skip the `modprefs.json` edit when it's unset.
- The game-running dialog has only "Close" (opening settings wouldn't help).
- While a stub is unimplemented, a marked item's tooltip shows the setup reasons instead of "Coming in Fxx".
- Markers and banner only refresh on settings changes, not when a folder disappears on disk; the guard catches that at run time.
