# 102 — Settings (F02): report

2026-11-29 · plan: `plans/102-settings.md`

## Result

Settings are implemented as planned: `QmmSettings` through `IOptionsMonitor`, layered defaults → `settings.json` →
`QMM_` environment variables → `--Name=value` arguments, `ISettingsStore.UpdateAsync` with reload, one validator per
`SettingKey`, `ISettingsValidationService` for the guard, and `IMissingFolderCreator` for the "create the mods folder"
offer. The spec's Settings and Command line sections describe the new rules.

## Changes outside the Settings concern

- `ISystemEnvironment.GetEnvironmentVariables()` (Core) with the real implementation (Platform) and the fake (Tests.Common),
  so environment overrides are tested without touching the process environment.
- `StartupOptions.SettingArguments` (an init property, so existing constructor calls are unchanged), filled by
  `StartupOptionsParser`.
- `ISteamCmdPlatform` (Core `SteamCmd/`) with Windows/Linux/macOS implementations and `AddQmmSteamCmdPlatform()`. F11
  can add the download URL there.
- Packages: `Microsoft.Extensions.Configuration`, `.Configuration.Binder`, `.Options`,
  `.Options.ConfigurationExtensions` 10.0.15 in QMM.Core.

## Verification (cloud container, Linux)

- `dotnet build QMM.slnx`: 0 warnings, 0 errors. `dotnet format QMM.slnx --verify-no-changes --severity info`: clean.
- Unit: 178 passed (91 new under `Settings/`, plus startup parsing and composition). Integration: 11 passed, 3
  Windows-only skipped (4 new: reload through `IOptionsMonitor`, restart, write probe).
- Windows and macOS: CI.

## Notes for later features

- No logging in F02 (F03 adds it). The load outcome is in `ISettingsFileReader.LastResult` (Missing / Loaded /
  Corrupt with the backup path / TooNew / Unreadable) for F03 to log and F06/F08 to show.
- A malformed environment or command-line value (`--LogRetentionDays=abc`) makes the options binder throw when the
  settings are first read. Those layers are for tests and CI; the file layer can't cause this.
- The game folder markers are in `GameFolderValidator`. F04's detectors return candidates without checking them; F08
  should validate each candidate with `ISettingsValidationService.Validate(candidate, SettingKey.GameFolder)`.
- Settings tests never touch the real `<AppData>`: resolving the settings reads `settings.json` and moves a corrupt
  one aside, so container tests that resolve settings pass `--app-data` to a temp folder.
