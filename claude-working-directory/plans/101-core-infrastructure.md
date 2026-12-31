# 101 — Core infrastructure (F01)

2026-11-29 · requested by the maintainer · brief: `plans/001-features.md`, F01

## Goal

Give every later feature the abstractions it needs so that no service touches the real file system, clock,
processes or HTTP directly, plus the app-data layout and a versioned, atomic JSON file store.

## Decisions

- **File system: wrap `System.IO.Abstractions` (TestableIO, MIT) instead of writing an own interface.** Later
  features need most of `File`, `Directory`, `Path` and `FileInfo`; a hand-written interface would grow to the same
  surface and its fake would be ours to maintain. TestableIO ships `MockFileSystem`, a mature in-memory fake. QMM.Core
  references only the interfaces package (`TestableIO.System.IO.Abstractions`), so Core still can't make OS calls;
  QMM.Platform references the wrappers (`TestableIO.System.IO.Abstractions.Wrappers`) and registers the real
  `FileSystem`. The test fake (`FakeFileSystem`, a `MockFileSystem` with fault injection) lives in
  `QMM.Tests.Common`. Recorded in `docs/decisions/0006-file-system-abstraction.md` (0005 is reserved for F23).
- **Interfaces in QMM.Core, per-OS implementations in QMM.Platform.** The brief says "`IAppDataPaths` in
  QMM.Platform". Core can't reference Platform (Platform references Core), so a Core service such as the later
  settings or state store couldn't use the paths if the interface lived in Platform. So `IAppDataPaths` and the
  small `IAppDataLocation` (the per-OS default root) are declared in Core, and the three OS implementations of
  `IAppDataLocation` live in `QMM.Platform/Windows`, `/Linux`, `/MacOS`. Only the root differs per OS; the sub-path
  layout is shared, so it is one class (`AppDataPaths`) instead of three copies.
- **Clock:** `IClock.UtcNow` (`DateTimeOffset`, always UTC). `SystemClock` lives in Core (no OS call).
- **Processes:** `IProcessRunner.RunAsync(ProcessRequest, Action<ProcessOutputLine>?, CancellationToken)` returns
  the exit code. Output lines are delivered one at a time (stdout and stderr serialized, never concurrently).
  Cancellation kills the whole process tree and throws `OperationCanceledException`. A missing executable throws
  `ProcessStartException`. The real `SystemProcessRunner` lives in QMM.Platform (shared, not per OS).
- **HTTP:** `AddHttpClient(HttpClientNames.Default)` with `User-Agent: QMM/<version> (+https://github.com/<repo>)`.
  This needs the version in Core, so `IVersionProvider` / `AssemblyVersionProvider` move from QMM.App to QMM.Core
  (all assemblies share the version from `Directory.Build.props`).
- **Environment:** `ISystemEnvironment` (environment variables, special folders) so the per-OS locations are tested
  with fake values on any OS. Real implementation in Platform.
- **JSON store:** `IJsonFileStore<T>` with the path per call (`LoadAsync(path)`, `SaveAsync(path, value)`), so one
  registration serves settings, state and queue. Format: a flat JSON object whose first property is
  `schemaVersion`, followed by `T`'s properties (camelCase, indented).
  - Missing file → `LoadAsync` returns `null`.
  - Older `schemaVersion` → `IJsonFileMigration<T>` steps (`FromVersion` → `FromVersion + 1`) run in order on the
    `JsonObject`; the current version is 1 + the number of registered migrations (none yet, so 1). The migrated
    data is written on the next save, not on load.
  - Newer `schemaVersion` → `JsonFileVersionTooNewException`; the file isn't touched. `SaveAsync` also refuses to
    replace such a file, so a caller that falls back to defaults can't overwrite it by accident.
  - Corrupt (invalid JSON, not an object, missing or invalid `schemaVersion`, deserialization fails) → the file is
    moved to `<name>.corrupt-<yyyyMMddTHHmmssZ>` (UTC from `IClock`, `_1`, `_2` appended on a clash) and
    `JsonFileCorruptException` reports where. Same on save if the existing file is unreadable.
  - Atomic save: write `<name>.tmp-<guid>` in the same folder, flush to disk, then `Move(temp, target,
    overwrite: true)`. On any failure the temp file is deleted and the target is untouched.
- **Registration:** per-feature extension methods, one line each in `CompositionRoot.Build`:
  `AddQmmCore()` (Core: clock, version, JSON store, HTTP), `AddQmmPlatform()` (Platform: file system, environment,
  process runner, OS-specific app-data location, chosen with `OperatingSystem.Is*()` there),
  `AddQmmAppData(string? rootOverride)` (Core: `AppDataOptions` + `IAppDataPaths`) and `AddQmmAppShell(...)`
  (App: lifetime, startup options, windows). Extension methods are the allowed "adapt syntax" statics.

## Out of scope

Settings (F02), logging (F03). The smoke tests keep their own small process runner (they don't reference the app).

## Tests

- Unit: app-data paths (override, every named path under the root, each OS location with a fake environment,
  relative `XDG_DATA_HOME` ignored, missing home folder), JSON store (round trip, `schemaVersion` first, missing
  file, migration chain, newer version refused on load and save, corrupt files moved aside with clash suffix,
  failed move or failed serialization leaves the old file and no temp file), migration validation, clock, HTTP
  client user agent, composition root resolves everything and `--app-data` routes `IAppDataPaths`.
- Integration: atomic replace on a real temp folder (old content kept when the write fails, no temp left),
  corrupt file moved aside on disk, `SystemProcessRunner` (stdout/stderr lines, exit code, cancellation kills).
