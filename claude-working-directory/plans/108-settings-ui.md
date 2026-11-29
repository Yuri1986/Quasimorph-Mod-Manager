# 108 — Settings window, first-run wizard, Game and Help menus (F08): plan

2026-11-29 · brief: `plans/001-features.md` → F08 · spec: "Settings", "First-run wizard", "Settings window", "Application menu"

## Design

- **Core, `GameLaunch/`:** `IGameLauncher.LaunchAsync()` runs the **Launch command** setting (split by `ILaunchCommandParser`: spaces separate, double quotes group) in the game folder, or, when it's empty, the per-OS default from `IDefaultLaunchCommandProvider` (QMM.Platform: Windows `Quasimorph.exe`; macOS `open Quasimorph.app`; Linux the native `Quasimorph.x86_64` if present, otherwise "set a Launch command"). It waits `GameLaunchOptions.EarlyExitWait` (3 s) for an immediate failure and throws `GameLaunchException` with a readable reason.
- **Core, `Settings/`:** `IMissingFolderCreator.CreateFolder(QmmSettings, SettingKey)` overload, so the UI can create the mods folder for settings it hasn't saved yet.
- **App, `Settings/`:** setting editors (`FolderSettingViewModel`, `TextSettingViewModel`, `ChoiceSettingViewModel`, `ToggleSettingViewModel`) built by `ISettingEditorFactory` from one table (key, read, apply to a draft, write to `settings.json`). `SettingsFormViewModel<TResult>` (base of the wizard and the Settings window) applies every editor to a copy of the effective settings and validates that draft live, so ✓/⚠/✗ and reasons update as the user types or picks. It writes only changed editors through `ISettingsStore.UpdateAsync`, so `settings.json` keeps holding only what the user set. The Settings window (`SettingsWindowViewModel`, modal) has every setting, Save/Cancel, "Run first-run wizard", "Open mods folder", "Open game data folder", "Launch game". `SettingsWindowOpener` replaces F07's placeholder.
- **App, `Setup/`:** `FirstRunWizardViewModel`: Game folder, Mods folder, Game data folder (detectors, ⚠ with a candidate list when several are found, "Detect again", folder pickers, "Create folder" when the mods folder is missing) and a SteamCMD placeholder step for F11. "Finish" (needs the first three valid) saves; "Skip for now" saves whatever is valid. `IFirstRunCheck` opens it after the main window opens when `settings.json` is missing or a required setting is invalid (not with `--exit-after-startup`).
- **App, `Game/` and `Shell/`:** `IGameActions` (launch, open mods folder, open game data folder), each through `IOperationGuard`, then `IGameLauncher` / `IFolderOpener`, with an error dialog on failure. Shared by the Game menu and the Settings window.
- **App, `Help/`:** Open log folder (current log session's folder) and an About dialog (version, repository link, MIT license). "Check for QMM updates" stays an F22 stub.
- **E2E:** the Exit flow dismisses the wizard ("Skip for now") first, because a temp app data folder has no `settings.json`.

## Not in F08

SteamCMD download (F11), GitHub token storage (F17; shown as set / not set), "Open Workshop page" for a selected mod (needs the library, F14).

## Tests

Unit: command-line parser, launcher (custom command, default, no default, early failure, start failure), default commands per OS, editors (parse errors, write only changes), wizard (detection: one / several / none, Detect again, Finish enabled, Finish and Skip saving, create folder), Settings window (live validation, Save writes changed values only, Run wizard result), game actions (guard refusal, launch error dialog, open folder), Help menu, first-run check, menus wired, container. Headless UI: wizard and Settings window render with AutomationIds and react to input.
