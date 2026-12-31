# 115 — Enable/disable, load order, auto-sort, load failures (F15): report

2026-11-29

## Result

The library list is now the game's load order. Each row's Enabled checkbox writes `Disabled`; dragging a row onto
another writes `Order` (row context menu Move up / Move down and Alt+Up / Alt+Down as the keyboard alternative).
Mods → Auto-sort load order runs a stable topological sort and reports cycles without writing; Mods → Clean up mod
list removes entries for mods that aren't installed and lists them. `Player.log` load failures show as a ⚠ in the
mod's Status cell (time and reason in the tooltip) and in the Problems panel; the panel's "Check Player.log" button
re-reads it through the guard. Every write goes through F10's `IModPrefsStore` (backup, atomic write, unknown keys
kept, no-op writes skipped). Design: `plans/115-load-order.md`. Spec: "Enable, disable and load order" extended.

Acceptance: test 2 (each of enable/disable, reorder, auto-sort, clean up and Check Player.log asks the guard and
changes nothing when refused), test 8 (disable writes `Disabled` plus a backup, through the real store; the in-game
check stays in F27), test 9 (auto-sort moves `Crynano_ModConfigMenu` before `blvcknwh1te_QM_MCM_IngameMenu`, in the
sorter, the service and the view model).

## Verification (Linux container, SDK 10.0.404)

- `dotnet build QMM.slnx`: zero warnings. `dotnet format QMM.slnx --verify-no-changes --severity info`: clean.
- `QMM.Tests.Unit`: 792 passed. `QMM.Tests.UI`: 35 passed (4 new: checkbox click, refused click restores the
  checkbox, drop of one row on another via `Avalonia.Headless` `DragDrop`, Alt+Up). `QMM.Tests.Integration`: 34 passed,
  3 skipped (unchanged).
- Linux goldens `MainWindow.Library` and `MainWindow.Empty` regenerated (Problems header now has "Check Player.log";
  checkboxes are interactive). Rendered identically on the host and in the SDK image. Windows and macOS have no
  goldens yet, so nothing for the maintainer to commit from this change.

## Decisions worth knowing

- Auto-sort appends installed mods missing from `Order` before sorting (QMM keeps every installed mod in `Order`
  anyway), so their dependencies count. Dependencies on mods that aren't installed are ignored by the sort.
- The `Player.log` time is the file's last write time: Unity's log lines carry no timestamp.
- Clean up refuses when a fresh scan finds no mods, so an unplugged drive can't empty `Order`.
- Clicking a checkbox or moving a row while the load order is unknown (unreadable `modprefs.json` at the last scan)
  rescans instead of guessing.
- Drag and drop lives in `LibraryView` code-behind (start drag on pointer move past 4 px, drop calls
  `LibraryViewModel.MoveAsync`); everything it decides is in the view model.

## Notes for later features

- F24 (E2E): AutomationIds `Library.Mod.Enabled.<folder>`, `Library.Mod.MoveUp` / `MoveDown` (context menu),
  `Library.Problems.CheckPlayerLog`, `Library.Mod.LoadFailure`.
- F27: confirm in-game that a disabled mod is off (test 8) and that the game honours the auto-sorted order.
