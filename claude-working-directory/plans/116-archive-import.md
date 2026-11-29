# 116 — Archive and folder import (F16): plan

2026-11-29

## Scope (from `001-features.md`)

Install mods from `.zip`, `.tar.gz`, `.tgz` or an unpacked folder: safe extraction into `<AppData>/staging/<guid>/`
(zip-slip, symlinks, 2 GB and 50,000-entry caps, `.7z`/`.rar` rejected), mod-root discovery at any depth with a
multi-select list, the archive `IModSource` (sanitized UniqueModName, `-2` suffixes), Mods → Add from archive / Add
folder, dropping a file on the main window, the one-time trust notice, and staging clean-up. Spec tests 21–24.

## Design

Core, `Archives/` (shared with F11's SteamCMD bootstrap, agreed with that thread):
- `IArchiveExtractor` (`IsSupported`, `ExtractAsync(archive, destination)`), BCL only (`ZipArchive`, `GZipStream` +
  `TarReader`). Throws `ArchiveExtractionException`.
- `IArchiveEntryPathResolver`: entry name → full path under the destination, or the reason it is unsafe (absolute,
  drive or `:` names, leaves the destination). Symlink, hardlink and device entries are rejected by the extractor.
- `ArchiveLimits` (2 GiB, 50,000 entries) registered as an instance, so tests inject small caps. Sizes are counted
  while copying, not trusted from headers.

Core, `Import/`:
- `IStagingArea`: creates and deletes `<AppData>/staging/<guid>/`.
- `IModRootFinder`: every folder with `modmanifest.json` at any depth, not descending into a found root.
- `IImportPreparer`: archive → rejects `.7z`/`.rar` and unknown types, hashes (SHA-256), extracts, finds roots; folder →
  copies (never moves, same caps, symlinks skipped). No roots → "No modmanifest.json found in <name>". Staging is
  deleted when preparing fails.
- `IImportModSourceFactory` → `ImportedModSource : IModSource` (source `archive`; folder imports record the folder name
  and no `sha256`). Never adopts or tracks by name; new folder = sanitized UniqueModName.
- `IModSource.GetNumberedFolderName(name, n)`: `TargetFolderSelector` asks the source for the suffix, so archives get
  `-2` and Workshop keeps `" (2)"`.
- `ModSource.IsUpdatable` and `DuplicateConflict.FoldersLosingUpdates`: the duplicate dialog warns when replacing a
  `workshop`/`github` mod with a source that can't update.

App, `Import/`:
- `ITrustNotice` (shown once; acknowledgement stored as `trustNoticeAcknowledged` in `settings.json`, not a setting in
  the Settings window).
- `IModRootSelector` → `ModRootPickerViewModel` dialog with checkboxes (UniqueModName, relative path) when there are
  several roots.
- `IModImportWorkflow`: guard (`Operation.Install`) → trust notice → prepare → select → install each → delete staging
  (always) → summary/error dialog.
- `ModImportViewModel` (singleton, busy flag): Add from archive (file picker), Add folder (folder picker), drop.
  The main window's code-behind forwards dropped paths only. The library rescans after an install.

## Tests

Unit: entry path resolver, root finder, target naming with `-2`, preparer on a fake file system (7z/rar, no manifest,
staging cleaned), workflow (guard, notice, selection, staging deleted on failure), picker view model, menu counts.
Integration: generated zips/tar.gz in temp folders (`../evil.txt`, absolute path, symlink, entry cap, size cap,
nested mods, tar.gz), tests 21–24 end to end on disk. UI: picker dialog renders; drop on the main window if the
headless platform supports it.
