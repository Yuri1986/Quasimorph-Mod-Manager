# 107 — Operation guard (F07): plan

2026-11-29 · brief: `plans/001-features.md` → F07 · spec: "Guard", Rules 5–6

## Design

- **Core, `Operations/`** (no UI):
  - `Operation` enum: every guarded command group (the spec's nine plus Add from Workshop, Check for mod updates, Sync unknown, Clean up mod list, Open mods folder, Open game data folder, so every Mods/Game menu item maps to one).
  - `IOperationRequirementsCatalogue` → `OperationRequirements(Operation, Action, Settings, RequiresGameClosed)`. An operation that needs the game closed gets `GameProcessNames` added. `RequiredSettings` is the union (for the banner).
  - `IOperationPreflight.CheckAsync(Operation)` → `OperationCheckResult` (invalid settings, running game). The game is only looked for when the settings are valid. `CheckRequiredSettings()` for the banner. Changes nothing.
  - `IOperationTracker` (singleton): `Begin(name)` returns a handle; `IsBusy`, `Running`, `Changed`. For F22.
- **App, `Operations/`**:
  - `IOperationGuard.EnsureAsync(Operation)` → `GuardDecision.Proceed/Refused`. Refusal shows `IDialogService.ShowErrorAsync` with one "• reason" line per setting and "Open settings"/"Close", or "Quasimorph is running (<process>)…" with "Close". Logs the refusal at Information.
  - `OperationMarkersViewModel` (singleton): one `OperationMarkerViewModel` per operation (`HasWarning`, `ToolTip`). Mods/Game menu view models expose `<Item>Marker` properties; `MainWindow.axaml` shows a ⚠ icon and binds the tooltip (stub text as `TargetNullValue`). Commands keep their enabled state.
  - `ISetupStatusMonitor` (singleton, disposable): validates the required settings once, fills the banner (display names) and every marker; started in `App.OnFrameworkInitializationCompleted`, re-runs on `IOptionsMonitor.OnChange` through `IUiDispatcher`.
- **App, `Settings/`**: `ISettingsWindowOpener`; `PlaceholderSettingsWindowOpener` until F08 (says where `settings.json` is). Used by the dialog's "Open settings" and the banner button (now enabled). File → Settings stays an F08 stub.
- **Settings (F02) change:** `ISettingValidator.DisplayName` is public and `ISettingsValidationService.GetDisplayName(key)` exists, so the banner can name settings without parsing reasons.

## Tests

Unit: catalogue (every operation, Rule 5 set, acceptance tests 2–4 mapping, union order), preflight (invalid settings, running game, valid), guard (dialog text/buttons, Open settings/Close, logging, Rule 5 operations, proceed), tracker, monitor (banner, markers, change follow-up, dispose), menu completeness (every Mods/Game command has a marker or is listed unguarded), banner button, container. Headless UI: ⚠ icon and tooltip on a marked item, others untouched.
