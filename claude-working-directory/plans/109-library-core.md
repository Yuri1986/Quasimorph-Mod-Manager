# 109 — Library core (F09)

2026-11-29 · requested by the maintainer · brief: `plans/001-features.md`, F09

## Goal

Read the mods folder into a model of installed mods (manifest, folder, source, state), and find the problems the
Problems panel shows, so F10 (install), F14 (library view) and F15 (load order) build on one model.

## Decisions

- **One concern folder `Library/` in QMM.Core** (`Abstractions/`, `Models/`, `Services/`), registered by
  `AddQmmLibrary()`, one line in `CompositionRoot`. No OS calls: everything goes through `IFileSystem`.
- **`IModsFolderResolver` already exists** (F02, `Settings/`): case-insensitive `<game>/mods` or the override. F09
  reuses it instead of adding a second one. `IModScanner.ScanAsync(modsFolder)` takes the resolved path, so the scanner
  doesn't depend on settings.
- **Manifest parser** (`IModManifestParser`): `System.Text.Json`, case-insensitive names, comments and trailing
  commas allowed, unknown fields ignored. Only the fields QMM uses are typed (`UniqueModName`, `Assemblies`,
  `Dependencies`), so an odd `SteamTags` or `RoomPresetNamespaceSlot` never makes a manifest invalid. Invalid JSON,
  wrong types or a blank `UniqueModName` give `ManifestStatus.Invalid` with a reason, never an exception. Blank list
  entries are dropped and names trimmed.
- **Source detection** (`IModSourceDetector`): state entry first, else `^([0-9]{6,12})( |$)` on the folder name
  (`[0-9]`, because .NET's `\d` also matches non-ASCII digits), else `ManualModSource`. The regex is an instance field,
  not a static.
- **Source union**: abstract `ModSource` record with `WorkshopModSource`, `GitHubModSource`, `ArchiveModSource`,
  `ManualModSource`, serialized polymorphically with a `kind` discriminator (`workshop`, `github`, `archive`, `manual`).
- **State store** (`IModStateStore` over `IJsonFileStore<ModStateDocument>` at `IAppDataPaths.StateFile`): `LoadAsync`,
  `SetAsync`, `RemoveAsync`. Keys are folder names, matched case-insensitively; the key wins over an entry's own
  `folder` field. Each call reads the file again (hand edits, as in acceptance test 7, are picked up). A corrupt file
  is moved aside by the JSON store, logged as a warning, and gives an empty result; a file from a newer QMM still
  throws. A `SemaphoreSlim` serializes read-modify-write, so the store is a **singleton** (it owns a disposable).
- **Sanitizer** (`IFolderNameSanitizer`): Windows-invalid characters and control characters become spaces on every OS,
  spaces collapse, leading spaces and trailing dots/spaces are trimmed, Windows device names get `_` after the stem.
  `TruncateTitle` cuts to 60 text elements (never splits an emoji or combining sequence). F10 composes
  `"<id> " + TruncateTitle(Sanitize(title))`.
- **Problem detector** (`IModProblemDetector`): missing/invalid manifest, duplicate `UniqueModName` (ordinal, as the
  game compares), missing dependency (no *enabled* mod provides it), loads before a dependency (both in `Order`).
  Disabled mods aren't checked for their own dependencies. Without a `ModLoadOrder` (no game data folder) every mod
  counts as enabled and the order check is skipped. Player.log failures are F15.
- **Scanner**: one `InstalledMod` per folder, sorted by name, with manifest result, source, state entry and
  `thumbnail.png` path (file names matched case-insensitively). Skips `*.qmm-tmp` / `*.qmm-old` and plain files. A
  missing mods folder gives an empty list.
- **Shared-code fix**: `JsonFileStore` treated only `JsonException` as corrupt content; a polymorphic value without its
  discriminator throws `NotSupportedException`, which crashed the load. It now counts as corrupt too (test in
  `Library/WhenStoringState/ForHandEditedFile`).
- Lifetimes: parser, detector, sanitizer, problem detector, scanner transient (stateless); state store singleton.

## Tests (unit only, fake file system)

Parser edge cases, ID regex table, source precedence, sanitizer and truncation tables, state round-trip for all four
kinds, JSON shape, case-insensitive keys, concurrent sets, hand-edited and corrupt files, scanner listing (acceptance
test 1 listing part), MCM duplicate (test 6 fixture), dependency and order problems, container resolution.

## Out of scope

UI (F14), `modprefs.json` (F10), Player.log (F15).
