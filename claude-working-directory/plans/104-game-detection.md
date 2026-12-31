# 104 — Game and game-data folder detection (F04)

2026-11-29 · requested by the maintainer · brief: `plans/001-features.md`, F04

## Goal

Per-OS detectors that return candidate folders for the game and the game data folder, for the first-run wizard
(F08) to show and the user to confirm.

## Decisions

- **Interfaces in QMM.Core, implementations in QMM.Platform.** The brief says "`IGameLocator` in QMM.Platform", but
  CLAUDE.md says Core declares every interface (Core can't reference Platform, and F08's view models must use them).
  So `QMM.Core/GameDetection/Abstractions` holds `IGameLocator`, `IGameDataLocator`, `IRegistryReader`,
  `IDriveEnumerator` and `IHeroicGogLibrary`; the implementations live under `QMM.Platform/<OS>/GameDetection`.
- **Result:** `Task<IReadOnlyList<DetectedFolder>> FindAsync(CancellationToken)`, where
  `DetectedFolder(Path, DetectionSource)` names where each candidate came from (`GogRegistry`, `CommonFolder`,
  `HeroicLibrary`, `HeroicWinePrefix`, `ApplicationsFolder`, `WindowsLocalLow`, `UnityNativeDefault`). Async because
  the Heroic files are read from disk and the wizard runs detection off the UI thread.
- **A candidate is a folder that exists.** Nothing else is validated: F02's validators decide whether it holds the
  game. Most reliable source first, duplicates removed (case-insensitive on Windows, ordinal elsewhere), paths
  normalized (full path, no trailing separator).
- **Failure = no candidates.** `FolderLocatorBase` (Shared) runs each source in its own `try`; a throwing source is
  logged as one warning and skipped. `HeroicGogLibrary` catches `JsonException` itself and logs one warning naming
  the file, so a malformed file gives exactly one warning. Cancellation still propagates.
- **Windows:** both GOG keys through `IRegistryReader` (`WindowsRegistryReader`, 64-bit view, `[SupportedOSPlatform]`),
  then `GOG\Quasimorph`, `GOG Games\Quasimorph` and `Program Files (x86)\GOG Galaxy\Games\Quasimorph` on every ready
  fixed drive (`IDriveEnumerator` → `FixedDriveEnumerator` over `IFileSystem.DriveInfo`), plus
  `%ProgramFiles(x86)%\GOG Galaxy\Games\Quasimorph`. Game data: `%USERPROFILE%\AppData\LocalLow\Magnum Scriptum LTD\Quasimorph`.
- **Linux:** `HeroicGogLibrary` reads native (`$XDG_CONFIG_HOME/heroic`, default `~/.config/heroic`) and Flatpak
  config folders. Lenient parsing because the format is unverified: `installed.json` as `{ "installed": [...] }` or a
  bare array; `winePrefix` under `"1429058266"` or at the root. Then `~/Games/Heroic/Quasimorph`, `~/GOG Games/Quasimorph`.
  Game data: every `drive_c/users/*/AppData/LocalLow/Magnum Scriptum LTD/Quasimorph` in each prefix and in
  `<prefix>/pfx` (Proton), then Unity's native default under `$XDG_CONFIG_HOME/unity3d`.
- **macOS:** `/Applications/Quasimorph.app`, `~/Applications/Quasimorph.app`; game data
  `~/Library/Application Support/Magnum Scriptum LTD/Quasimorph`. No native build → no candidates, no warning.
- **Lifetimes:** everything transient (no state, nothing to dispose). Registered by `AddQmmGameDetection()` in
  QMM.Platform, one line in the composition root. `ILogger<T>` already resolves (`AddHttpClient` calls `AddLogging`);
  F03 adds the Serilog provider.
- **Packages:** `Microsoft.Extensions.Logging.Abstractions` (Platform), `Microsoft.Extensions.Diagnostics.Testing`
  (unit tests, `FakeLogger`), both MIT.

## Tests

- Unit (`GameDetection/When.../For...`): fake registry, fake drives, `FakeFileSystem`, `FakeLogger`, Heroic fixtures
  as embedded resources (`GameDetection/Fixtures`, marked unverified). Every OS's rules run on every OS, with paths
  built by `Path.Combine` under the temp folder.
- Unit: `FixedDriveEnumerator` with NSubstitute drives; the container resolves both locators.
- Integration: `WindowsRegistryReader` against well-known keys, Windows only (`[RunOn(OS.Windows)]`), read-only.

## Out of scope

Wizard UI (F08), verifying Heroic on a real machine (F25), CrossOver/Lutris/Bottles (manual setup per spec).
