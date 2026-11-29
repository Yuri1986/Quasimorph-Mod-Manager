# 114 — Library view and Problems panel (F14): report

2026-11-29

## Result

The main window lists every mod folder with thumbnail, title, UniqueModName, source (with Workshop ID, `owner/repo`
or archive name), enabled state (read-only), load position, status and dependencies. The Problems panel under it
shows F09's problems; a duplicate UniqueModName offers one "Keep <folder>" button per copy, which removes the others
through F10's `IModRemovalWorkflow` and rescans. Mods → Refresh is guarded by the Scan operation; the startup scan
runs when the window opens and is skipped silently while Scan's settings are invalid. Design: `plans/114-library-view.md`.
Spec: three bullets added to "Library view (main window)". F14's index row now lists F10 as a dependency.

## Verification (Linux container, SDK 10.0.404, after merging main with F10)

- `dotnet build QMM.slnx`: zero warnings.
- `dotnet format QMM.slnx --verify-no-changes --severity info`: clean.
- `QMM.Tests.Unit`: 644 passed. `QMM.Tests.UI`: 20 passed (5 new, plus the Linux golden for the library).
- Windows and macOS: CI.

## Notes

- The main window changed, so `MainWindow.Empty.linux.png` was regenerated and `MainWindow.Empty.windows.png` was
  removed (it would no longer match). The Windows goldens for `MainWindow.Empty` and `MainWindow.Library` skip until
  someone commits the candidates from the CI artifact `golden-candidates`; the cloud container can't download it.
- `dotnet format` rewrites an `if (...) return X; return switch {...}` into a ternary with broken indentation and
  then fails its own verify; keep such logic inside the switch (`_ when ... =>`).
- F15: the Enabled checkbox is display-only (`IsHitTestVisible=False`); `ModRowViewModel` is immutable, so F15 will
  need a mutable enabled state and a command per row.
- F18: `ModStatus` already holds every spec status; `IModStatusResolver` only sets the four known without a network
  check.
