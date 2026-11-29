# 115 — Enable/disable, load order, auto-sort, load failures (F15): plan

2026-11-29

## Scope (from `001-features.md`)

Guarded enable/disable checkbox writing `Disabled`, drag-and-drop load order writing `Order`, a stable topological
auto-sort that reports cycles, "Clean up mod list", and the `Player.log` load-failure parser shown next to the mod.
Everything writes through F10's `IModPrefsStore` (backup, atomic write, unknown keys kept, no-op writes skipped).

## Design

Core, `LoadOrder/` (pure edits, then one service that applies them to `modprefs.json`):
- `ILoadOrderEditor` (pure): `SetEnabled`, `Move(name, anchor, Before|After)` (a name missing from `Order` is
  inserted; an anchor missing from `Order` means "append"), `CleanUp(installed names)`. Entries for mods that aren't
  installed keep their place in every edit except clean-up.
- `ILoadOrderSorter` (pure): stable topological sort. Kahn's algorithm that always places the earliest ready entry,
  so a mod only moves when a dependency forces it. Installed mods missing from `Order` are appended first (QMM keeps
  every installed mod in `Order`, spec "Game data folder"). Dependencies on names that aren't in the list are ignored.
  When entries are left that can't be placed, the strongly connected components among them are reported as
  `DependencyCycle`s (a shortest path back to the first member) and the order is returned unchanged.
- `ILoadOrderService`: runs each edit inside `IModPrefsStore.UpdateAsync`, so it applies to the file as it is now,
  and returns the written `ModLoadOrder` (null when the game data folder isn't set). Logs each change at Information.

Core, `LoadFailures/`:
- `IPlayerLogParser`: `Failed init mod in Mods\<folder> directory, reason: <first line>` (either slash, any
  case, optional leading path), one entry per folder.
- `IPlayerLogReader`: reads `<game data folder>/Player.log` (shared read, the game may hold it open). Its timestamp is
  the file's last write time (UTC), since Unity's log lines carry none. Null when unset or missing.
- `ModProblemKind.LoadFailed` with `ModProblem.LoggedAt`.

App, `Library/`:
- The list becomes the load-order list: rows sorted by position in `Order`, then mods missing from it (by folder),
  then folders without a manifest.
- `ModRowViewModel` gets observable enabled state, position, status and load failure, and per-row commands
  (toggle, move up, move down) that call back into `LibraryViewModel` through `IModRowActions`.
- Enable/disable and reorder guard `EnableDisable` / `Reorder`, write through the service, then update the rows in
  place (Mods.Move, selection kept) and recompute the problems with `IModProblemDetector`. Auto-sort and clean up
  (Mods menu) guard `Reorder` / `CleanUpModList`, scan fresh, write, and show the result (cycles in an error dialog,
  removed entries in a message). Clean up refuses when the scan found no mods, so an unplugged drive can't wipe
  `Order`.
- Drag and drop: code-behind wiring only (start a drag from a row, drop on a row → `LibraryViewModel.MoveAsync`).
  Accessible alternative: row context menu Move up / Move down, and Alt+Up / Alt+Down on the selected row.
- Load failures: the scan reads `Player.log` when the `LoadFailurePanel` preflight passes (silently, like the startup
  scan); a "Check Player.log" button by the Problems header runs it through the guard (acceptance test 2). Failures
  show as a ⚠ in the row (tooltip with time and reason) and as Problems entries.

## Tests

- Unit: editor, sorter (stability, test 9, cycles incl. self-dependency, missing deps, duplicates), parser fixture
  lines, reader, service over the real `ModPrefsStore` on the fake file system (test 8: `Disabled` plus a backup).
- View model: toggle/move/auto-sort/clean up go through the guard and change nothing when refused (test 2), rows and
  problems update, cycles and errors reported.
- Headless: checkbox click writes; a drop of one row on another reorders (Avalonia.Headless `DragDrop`).
- Linux goldens for the main window change (new column/button); regenerated in the Docker image.
