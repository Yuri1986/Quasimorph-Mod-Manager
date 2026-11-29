# 114 — Library view and Problems panel (F14): plan

2026-11-29

## Scope (from `001-features.md`)

Library list (thumbnail, title, UniqueModName, source, enabled, load position, status, dependencies), the Problems
panel with "keep one" for duplicates, and the guarded Refresh plus the startup scan.

## Dependency on F10

F14 reads the load order and removes duplicates through F10's types, agreed with the F10 thread before coding:

- `QMM.Core.ModPrefs.Abstractions.IModPrefsStore.LoadAsync` → `ModLoadOrder?` (null without a game data folder;
  throws `ModPrefsUnreadableException` for an invalid file).
- `QMM.App.Removal.Abstractions.IModRemovalWorkflow.RemoveAsync(InstalledMod)` → `bool` (guard, confirmation, tracker
  and error dialog inside).

The F14 branch merges `main` after F10 lands; it defines no copies of these types.

## Design

Core (`Library/`):
- `ModStatus` enum with every status from the spec; `IModStatusResolver` sets the four known without a network check
  (Disabled > Not updatable for archive/manual > Unknown baseline for Workshop without `timeUpdated` > Up to date).
- `LibrarySnapshot` (mods, load order, problems) and `ILibraryLoader`: settings → `IModsFolderResolver` →
  `IModScanner` → `IModPrefsStore` → `IModProblemDetector`. An unreadable `modprefs.json` is a warning, not a failure.

App (`Library/`):
- `LibraryViewModel` (singleton: rows, problems, owns thumbnails): `RefreshCommand` guarded by `Operation.Scan`;
  `LoadOnStartupAsync` checks the preflight silently and skips when Scan's settings are invalid; "keep one" removes the
  other copies through the removal workflow, then rescans.
- `ModRowViewModel`, `ModProblemViewModel`, `KeepOneOptionViewModel`; `IModDisplayFormatter` for all texts;
  `IThumbnailLoader` decodes `thumbnail.png` through `IFileSystem`.
- `LibraryView` replaces the main window's placeholder: a header row, a `ListBox` with fixed columns (no new package
  for a DataGrid), and the Problems panel under it. Every interactive element has an AutomationId
  (`Library.List`, `Library.Mod.<folder>`, `Library.Problems`, `Library.Problem.Keep.<folder>`, ...).
- Mods → Refresh binds to the library's command; the startup scan starts on `MainWindow.Opened`.

## Tests

- Unit: status resolver, loader (fake file system, substitute modprefs store), formatter, view model (refresh,
  refused guard, scan failure, startup scan, keep one).
- UI (headless): rows and columns for the acceptance-test-1 fixture, empty state, Problems panel with Keep buttons
  (acceptance test 6), golden screenshot of the library per OS.
