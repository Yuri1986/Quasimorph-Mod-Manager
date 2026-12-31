# 102 — Settings (F02)

2026-11-29 · requested by the maintainer · brief: `plans/001-features.md`, F02

## Goal

Typed, validated settings stored only in `<AppData>/settings.json`, read everywhere through
`IOptionsMonitor<QmmSettings>`, with one validator per setting for the later guard (F07) and settings UI (F08).

## Decisions

- **Two models.** `QmmSettings` (Core `Settings/Models`) is the options type the app reads: every row of the spec's
  settings table except the GitHub token, effective values after layering. `SettingsFile` is what
  `settings.json` holds: the same properties, all nullable (null = not set, fall through to the default), plus
  `[JsonExtensionData]` so unknown keys survive a save. `SettingKey` names each table row, including `GitHubToken`.
- **Layering** (later wins): compiled-in defaults → `settings.json` → `QMM_` environment variables → command line.
  - Defaults come from `ISettingsDefaults` (they depend on `<AppData>`: SteamCMD and log folders).
  - Defaults and the file are merged property by property in one configuration provider
    (`SettingsFileConfigurationProvider`), then flattened. A list in the file therefore replaces the default list
    instead of being merged index by index (the usual `Microsoft.Extensions.Configuration` array pitfall), and an
    empty list stays empty so the "not empty" rule can fail.
  - The file is read through `IJsonFileStore<SettingsFile>` (F01), so migrations, corrupt-file handling and
    "newer schemaVersion" refusal are the store's. A value of the wrong type (for example `"logRetentionDays":
    "abc"`) makes the file unreadable: it is moved aside and defaults apply, as the spec says for unreadable files.
    The last load result (`Loaded`, `Missing`, `Corrupt` with the backup path, `TooNew`, `Unreadable`) is kept in
    `ISettingsFileReader.LastResult` for the UI to report.
  - Environment variables come from `ISystemEnvironment` (new member `GetEnvironmentVariables()`), not the
    process-wide provider, so tests use fake values and never race each other. `QMM_LogLevel`,
    `QMM_GameProcessNames__0` (`__` is the section separator, as in .NET).
  - Command line: only arguments of the form `--<Setting>=<value>` (for example `--LogLevel=Debug`).
    `StartupOptionsParser` collects them into `StartupOptions.SettingArguments`; other switches are untouched and
    unknown arguments stay ignored.
  - Configuration keys are the `QmmSettings` property names (case-insensitive), so the camelCase file binds directly.
- **Reload:** settings.json is edited through the Settings window, so `ISettingsStore.UpdateAsync` reloads the
  configuration after a save (no file watcher: deterministic, no timing in tests). `IOptionsMonitor` sees the
  change through `ConfigurationChangeTokenSource<QmmSettings>`.
- **`ISettingsStore.UpdateAsync(Func<SettingsFile, SettingsFile>)`** loads the file (not the layered values, so an
  environment or command-line override is never written to disk), applies the change, saves atomically and reloads.
  Updates are serialized with a lock, so the store is a singleton (it owns a `SemaphoreSlim`).
- **Validators:** `ISettingValidator { SettingKey Key; SettingValidationResult Validate(QmmSettings) }`, one per
  key; settings without a rule (the three switches, launch command, GitHub token) use
  `NoRuleSettingValidator(key)`. Reasons name the setting and the path: `"Mods folder: <path> doesn't exist"`.
  Path settings must be absolute. Folder checks go through `IFolderProbe` (on `IFileSystem`).
- **`ISettingsValidationService`**: `Validate(params SettingKey[])` against the current settings (all keys when none
  are given) and `Validate(QmmSettings, params SettingKey[])` for unsaved values in the wizard. It throws at
  construction unless every key has exactly one validator.
- **Mods folder:** empty means derived, `<game>/mods` matched case-insensitively (`IModsFolderResolver`, used by the
  validator now and the library later). A missing mods or log folder whose parent exists is reported with
  `CreatableFolder`; `IMissingFolderCreator.CreateFolder(key)` creates it and re-validates (the UI offer is F08).
- **Launch command:** empty means "launch the game executable" on Windows and macOS; on Linux it stays empty. The
  launcher (F08) decides; no OS-specific default is compiled in.
- **Game folder rule:** a `Quasimorph_Data` folder plus `Quasimorph.exe` (the GOG Windows build, also under Wine) or
  `Quasimorph.x86_64` (a native Linux build), or a `Quasimorph.app` bundle (macOS, unverified).
- **SteamCMD folder rule:** per OS through `ISteamCmdPlatform.ExecutableName` (`steamcmd.exe` / `steamcmd.sh`),
  implemented in `QMM.Platform/<OS>/SteamCmd`. F11 can extend the interface with the download URL.
- **GitHub token:** reserved only as `SettingKey.GitHubToken` (always valid, optional). It isn't in `QmmSettings` or
  `SettingsFile`, and an unknown `gitHubToken` key in the file never reaches the configuration. F17 adds protected
  storage.
- **Lifetimes:** configuration root, store and file reader are singletons (disposable or shared state); defaults,
  validators, validation service, resolver, probe and creator are transient.
- **Registration:** `AddQmmSettings(settingArguments)` in Core and `AddQmmSteamCmdPlatform()` in Platform, one line
  each in `CompositionRoot.Register`, to stay out of the way of the parallel F04, F05 and F12 threads.
- **No logging yet.** F03 adds logging; the load result is exposed instead, so nothing is lost.

## Out of scope

Detection (F04), settings UI and the create-folder prompt (F08), the guard (F07), protected token storage (F17).

## Tests

- Unit: one passing and one failing test per validator rule (fake file system, substituted probe for "not
  writable"); layering order (defaults < file < env < command line) and list replacement; store round-trip with
  unknown keys kept and overrides not written; corrupt / too-new files fall back to defaults with a status;
  validation service and creator; startup parser collects `--Name=value`; container resolves everything and keeps
  singletons shared.
- Integration: real temp `settings.json`: `IOptionsMonitor` reloads after `UpdateAsync` and fires `OnChange`;
  settings survive a restart (new container); the real folder probe sees a writable temp folder.
