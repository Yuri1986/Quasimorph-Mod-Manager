# 116 — Archive and folder import (F16): report

2026-11-29

## Done

- **Core `Archives/`:** `IArchiveExtractor` (`.zip`, `.tar.gz`, `.tgz`; BCL only) and `IArchiveEntryPathResolver`.
  Rejects `..` escapes, absolute and drive names, `:` names, symlinks/hardlinks/devices; a zip's names are all checked
  before the first write; size counted while writing; caps from `ArchiveLimits` (2 GB / 50,000, injectable). Agreed
  with the F11 thread as the shared extractor (`AddQmmArchives()`).
- **Core `Import/`:** `IStagingArea`, `IModRootFinder` (any depth, nested roots skipped, invalid manifests reported),
  `IImportPreparer` (archive: `.7z`/`.rar` hint, SHA-256, extract; folder: capped copy, links skipped, refuses a folder
  that holds the staging folder; staging deleted on every failure), `ImportedModSource` + factory.
- **Install path changes:** `IModSource.GetNumberedFolderName` (archive `-2`, Workshop keeps `" (2)"`);
  `ModSource.IsUpdatable`; `DuplicateConflict.FoldersLosingUpdates`, shown by the duplicate dialog.
  `ArchiveModSource.Sha256` is nullable (folder imports).
- **App `Import/`:** `ModImportWorkflow` (guard → trust notice → prepare → picker → install each → staging deleted
  always → summary/error dialog), `SettingsTrustNotice` (`trustNoticeAcknowledged` in `settings.json`),
  `ModRootPickerViewModel`/`View` (checkboxes, AutomationIds `ModRootPicker.*`), `ModImportViewModel` (menu commands,
  drop, rescan after an install). Main window accepts dropped files and folders (code-behind forwards local paths).
- Spec updated ("Mod sources and identity", "From archive", trust notice).

## Tests

Unit: entry paths, root finder, preparer (rejections, caps, copy-not-move, hash), imported-mod naming and the
duplicate warning, workflow (single/multi/cancel/guard/notice/no-manifest/warnings), picker, trust notice, commands,
container. Integration (real disk): crafted zip/tar.gz (`../evil.txt`, absolute, links, entry and size caps, nested
tar.gz) and spec tests 21–24 plus Add folder. UI: the picker dialog renders both mods with checkboxes and returns the
ticked ones.

## Not done / notes

- No headless drop test: Avalonia 12's headless platform needs a storage provider to put files in a drag's
  `DataTransfer`. The code-behind only forwards paths; the drop command is covered by view model tests. Worth an E2E
  flow in F24.
- Smoke tests were not run locally (no Xvfb in the cloud image); CI runs them.
