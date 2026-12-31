# 101 — Core infrastructure (F01): report

2026-11-29 · plan: `plans/101-core-infrastructure.md`

## What was built

| Area | Interface (QMM.Core) | Real implementation | Test fake (QMM.Tests.Common) |
| --- | --- | --- | --- |
| File system | TestableIO `IFileSystem` (ADR 0006) | `FileSystem` (Platform registers it) | `FakeFileSystem` (`MockFileSystem` + `MoveFault`) |
| Clock | `IClock` | `SystemClock` (Core) | `FakeClock` |
| Processes | `IProcessRunner` | `SystemProcessRunner` (Platform/Shared) | `ScriptedProcessRunner` |
| HTTP | `IHttpClientFactory`, named client `HttpClientNames.Default`, `IUserAgent` | `AddHttpClient` + `UserAgent` | `StubHttpMessageHandler`, `StubHttpClientFactory` |
| Environment | `ISystemEnvironment` | `SystemEnvironment` (Platform/Shared) | `FakeSystemEnvironment` |
| App data | `IAppDataPaths`, `IAppDataLocation`, `AppDataOptions` | `AppDataPaths` (Core); `WindowsAppDataLocation`, `LinuxAppDataLocation`, `MacOSAppDataLocation` | — (tests use the real classes with a fake environment) |
| JSON files | `IJsonFileStore<T>`, `IJsonFileMigration<T>` | `JsonFileStore<T>` | — (tests use the real store on `FakeFileSystem`) |

`IVersionProvider` and `AssemblyVersionProvider` moved from QMM.App to QMM.Core (namespace `QMM.Core.Versioning`),
because the HTTP `User-Agent` needs the version.

Registration: `CompositionRoot.Build` now has one line per feature: `AddQmmCore()`, `AddQmmPlatform()`,
`AddQmmAppData(options.AppDataPath)`, `AddQmmAppShell(options, lifetime)`.

## Acceptance criteria

| Criterion | Evidence |
| --- | --- |
| `--app-data <temp>` routes every path under the temp folder | `CompositionRootTests.AppDataSwitch_RoutesEveryAppDataPathUnderThatFolder`, `AppDataPathsTests.Override_*`; smoke test starts the published app with `--app-data` |
| Default `<AppData>` per OS matches the spec table | `AppDataLocationTests` (all three rules run on every OS with a fake environment); `CompositionRootTests.WithoutAppDataSwitch_*` on the real OS in CI |
| A crash during save leaves the previous file intact | `JsonFileStoreTests.Save_FailingWhenReplacingTheTarget_*`, `Save_FailingWhileSerializing_*`; on disk: `JsonFileStoreOnDiskTests.Save_ThatCantReplaceTheTarget_KeepsThePreviousFile` |
| A newer `schemaVersion` is refused without being overwritten | `JsonFileStoreTests.Load_NewerVersion_*` and `Save_OverANewerVersion_*` |

## Verification (Linux, cloud container, SDK 10.0.404)

- `dotnet build QMM.slnx`: 0 warnings, 0 errors.
- `dotnet format QMM.slnx --verify-no-changes --severity info`: clean; a cleanup run produced no diff.
- `dotnet test --solution QMM.slnx` (no Live, no E2E, under `xvfb-run`): 56 passed, 0 failed (unit 44, integration 8,
  plus the existing UI, WebScript and smoke tests). Windows and macOS: see the PR's CI.

## Decisions worth a look

- **Interfaces live in Core, per-OS implementations in Platform.** The brief put `IAppDataPaths` in QMM.Platform, but
  Core can't reference Platform, so later Core services (settings, state, queue stores) couldn't use it. Only the
  per-OS default root (`IAppDataLocation`) has three implementations; the sub-path layout is one shared class.
- **`SaveAsync` also guards the existing file:** it refuses to replace a file with a newer `schemaVersion`, and moves
  an unreadable one aside before saving. Without this, a caller that falls back to defaults after a failed load would
  overwrite the newer or corrupt file on its next save.
- **Stdin is closed** for child processes, so a program that prompts (SteamCMD can) sees end-of-file instead of
  hanging forever.

- **Lifetimes and files (rules from the maintainer, 2026-11-29, in CLAUDE.md):** singletons for shared state or disposables
  (`IAppDataPaths`, `IVersionProvider`, `IUserAgent`, plus instances created outside the container and
  `AddHttpClient`'s own registrations); transient for stateless services (`IFileSystem`, `IClock`, `IProcessRunner`,
  `ISystemEnvironment`, `IAppDataLocation`, `IJsonFileStore<T>`, the app-shell services). A unit test fails when a
  QMM `IDisposable` is registered as transient. Test helpers that shared one file were split or nested privately.

- **Folder structure (maintainer, 2026-11-29, in CLAUDE.md "Folders inside projects"):** concerns with
  `Abstractions/`, `Models/`, `Services/`, `Exceptions/`; Platform split by OS first; App MVVM per concern; tests in
  `When.../For.../Should...` folders and classes. The scaffold placeholder `TempFolderFileTests` was removed (the
  on-disk store tests replace it), so the default run has 57 tests.

## Left for later

- Stray `*.tmp-<guid>` files from a hard kill (power loss between write and replace) are not cleaned up yet. They are
  harmless; F03 or F10 can sweep them at startup if it matters.
- The smoke tests keep their own small process runner, since they don't reference the app's projects.
- F05 still needs the maintainer's answer on `static partial` P/Invoke declarations (unchanged by F01).
