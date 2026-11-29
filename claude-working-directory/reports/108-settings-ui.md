# 108 — Settings window, first-run wizard, Game and Help menus (F08): report

2026-11-29 · plan: `plans/108-settings-ui.md`

## Result

Implemented as planned. Locally on Linux: unit (610), headless UI (26) and integration (30) tests pass; `dotnet format --verify-no-changes --severity info` leaves no diff; zero warnings. The main window's golden screenshot is unchanged (only menu item tooltips and submenu headers changed).

- File → Settings / Run first-run wizard, Game → Launch game / Open mods folder / Open game data folder, Help → Open log folder / About are live. Help → Check for QMM updates stays the F22 stub.
- Spec acceptance test 1 (wizard part) and 2 (skip path) are covered with fake detectors: `Setup/WhenRunningFirstRunWizard`, `Setup/WhenClosingFirstRunWizard/ForSkip`.
- The E2E Exit flow now clicks "Skip for now" first (`Wizard.Skip`), because a temp app data folder opens the wizard.

## Notes for later features

- **F11 (SteamCMD):** the wizard's SteamCMD step is `FirstRunWizardViewModel.SteamCmdFolder` plus the note `Wizard.SteamCmdNote` in `FirstRunWizardView.axaml`. Add the download button and progress there. "Finish" deliberately ignores SteamCMD today; decide whether it should require it once QMM can download it. Until then the SteamCMD folder is invalid by default, so the banner lists it and the wizard opens on every start until the user points it at a SteamCMD folder or F11 bootstraps one.
- **F14 (library):** the Settings window's "Open Workshop page for the selected mod" is left out; it needs a selection. Add it in `SettingsWindowView.axaml` or, more naturally, in the library's context menu.
- **F17 (GitHub token):** the Settings window shows `IGitHubTokenStatus.IsSet` as "Set"/"Not set" (`Setting.GitHubToken.Status`). Put the token editor next to it.
- **New setting:** add a row to `SettingEditorFactory.CreateAll()` (read, apply to the draft, write to `SettingsFile`) and to `SettingsFormViewModel.Copy`. `ForEverySetting.EachSettingOfTheTableHasAnEditorExceptTheToken` fails until it has an editor.
- **Opening the wizard or Settings from code:** inject `IFirstRunWizardOpener` / `ISettingsWindowOpener`; both ignore a second call while their window is open.
- **Tests:** `SettingsFormFixture` (Tests.Common) builds the real settings services on a fake file system with fake detectors, picker, dialogs and game actions.

## Choices worth a second look

- **Launch command parsing** is deliberately simple (spaces separate, double quotes group, no escapes). A Heroic user on Linux writes `xdg-open heroic://launch/gog/1429058266`. The game counts as started if it is still running after 3 seconds or exits with 0 in that time.
- **Saving:** only changed values are written, and an empty box removes the key (default applies). Invalid values can be saved; only unparsable numbers block Save. An override from `QMM_` variables or the command line is shown as the starting value; saving a change writes it to the file, but the override still wins for the current run.
- **Wizard:** both "Finish" and "Skip for now" save only valid values; "Finish" additionally needs Game, Mods and Game data folders valid. Closing the window with ✕ saves nothing.
- **Settings window "Run first-run wizard"** saves the changes first, then closes and opens the wizard (no stacked modal windows).
- **Startup:** the wizard is skipped with `--exit-after-startup` so the smoke test keeps measuring a plain start.
- Menu items that open a window now end with "..." (Settings..., Run first-run wizard..., About...).
