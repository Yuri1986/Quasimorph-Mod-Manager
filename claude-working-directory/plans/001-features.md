# 001 — Feature implementation plan

2026-11-29 · requested by the maintainer · source: `docs/spec.md` and `CLAUDE.md` on `main` after the scaffold (PR #1)

This plan splits the spec into 27 items. Each one is meant for one thread and one pull request. Every item lists what it depends on, the spec sections it covers, its acceptance criteria (with the spec's numbered acceptance tests where they apply), its test approach, and a brief for starting its thread. Each brief is self-contained, so it can be pasted on its own.

**Scope change (2026-11-29):** The maintainer dropped macOS as a target (ADR 0009). QMM ships for Windows and Linux only. macOS mentions in the briefs of merged features below are history; open features ignore them.

## How to use this plan

- **One feature, one thread, one PR.** Branch `feature/fNN-<slug>` in its own worktree (CLAUDE.md, "Repository and solution"). After the merge, run the `close-worktree` skill.
- **Each thread writes its own plan and report:** `claude-working-directory/plans/NNN-<slug>.md` before coding (NNN = 100 + the feature number, so F07 → `107-operation-guard.md`), and `reports/NNN-<slug>.md` when done. This file stays the index. Tick the status column below in the same PR that finishes a feature.
- **Scope changes:** if a feature turns out bigger than one PR, split it in its own thread and update this file in that PR.
- **Spec changes:** when a feature changes behaviour, it updates `docs/spec.md` in the same PR (CLAUDE.md, definition of done).

## Parallel work and merge conflicts

Every feature touches the composition root, and most touch `MainWindow.axaml` and the menu. To keep parallel threads mergeable:

- **Run two or three threads at a time, from different lanes** (see the order below), not two neighbours on the critical path.
- **Each feature registers its services through its own extension method** (`services.AddQmmSettings()`, `services.AddQmmSteamCmd()`, ...) in the project that owns the services. `CompositionRoot.Build` only calls them, one line per feature. These extension methods only adapt syntax, which CLAUDE.md allows as static members.
- **F06 creates the full menu with every item as a disabled stub**, each bound to a command on the main view model that later features fill in. Later features then change one binding, not the menu structure.
- Rebase onto `main` before opening the PR; the merge is a squash.

## SOLID questions to settle up front

- **P/Invoke:** Windows trash (`SHFileOperation`) and anything that needs Win32 calls use `[LibraryImport]`, which must be `static partial` methods. The plan treats them as statics the framework requires (CLAUDE.md's allowed list), kept `internal` inside the one class that implements the injected interface (`WindowsTrash`, ...). **Confirmed by the maintainer on 2026-11-29** (recorded in `docs/solid-exceptions.md`). Registry access uses `Microsoft.Win32.Registry`, which needs no P/Invoke.
- **Avalonia file and folder pickers** (`IStorageProvider`) are wrapped behind `IFilePickerService` so view models stay testable. That isn't an exception.

## Order

The critical path reaches "install a Workshop mod by ID" at F13, before the library UI (F14, F15). This lets the maintainer install real mods on their own copy early and check the spec's unverified points, such as what the game does with a mod that isn't in `Order`.

| Wave | Start when | Lane A (core path) | Lane B (side) | Lane C (independent) |
| --- | --- | --- | --- | --- |
| 1 | now | F01 | — | F21, F23 |
| 2 | F01 merged | F02 | F04, F05, F12 | F26 when the repo is public |
| 3 | F02 merged | F03, then F06 | F09 | — |
| 4 | F06 merged | F07, then F08 | F10 (after F07) | F25 (after F04) |
| 5 | F08, F10 merged | F11, then F13 | F14, then F15 | F16 |
| 6 | F13, F16 merged | F17, then F18 | F19, then F20 | — |
| 7 | F18, F21, F28 merged | F22 | F24 (after F23, F19) | F28 (after F21; can run earlier) |
| 8 | all merged | F27 | — | — |

## Index

| # | Feature | Depends on | Size | Spec acceptance tests | Status |
| --- | --- | --- | --- | --- | --- |
| F01 | Core infrastructure | — | M | — | ☑ |
| F02 | Settings | F01 | M | (validators for 1–4) | ☑ |
| F03 | Logging | F02 | M | — | ☑ |
| F04 | Game and game-data detection | F01 | M | 1, 15 (partly) | ☑ |
| F05 | Trash, process detection, shell open | F01 | M | 10, 11, 15 (partly) | ☑ |
| F06 | App shell | F03 | M | — | ☑ |
| F07 | Operation guard | F02, F05, F06 | S | 2, 3, 4, 11 (mechanism) | ☑ |
| F08 | Settings window, first-run wizard, Game and Help menus | F04, F07 | L | 1, 2 | ☑ |
| F09 | Library core | F01, F02 | M | 1 (detection part) | ☑ |
| F10 | Install pipeline, modprefs store, Remove | F05, F07, F09 | L | 7 (keep user files), 10 | ☑ |
| F11 | SteamCMD | F08 | M | 1 (bootstrap), 4, 15 (hint) | ☑ |
| F12 | Steam Web API client | F01 | S | — | ☑ |
| F13 | Download queue, Add by ID/URL, collections (split: F13a queue and Add by ID/URL, F13b collections) | F10, F11, F12 | L | 5, 6, 14 | ☑ |
| F14 | Library view and Problems panel | F07, F09, F10 | M | 1, 6 | ☑ |
| F15 | Enable/disable, load order, auto-sort, load failures | F10, F14 | M | 2, 8, 9 | ☑ |
| F16 | Archive and folder import | F10 | M | 21–24 | ☑ |
| F17 | GitHub source | F13, F16 | L | 25–28 (install part) | ☑ |
| F18 | Mod updates and startup sequence | F13, F17 | L | 7, 16, 17, 18, 25, 28 | ☑ |
| F19 | Workshop browser window | F13 | M | 12 (toolbar part), 13 | ☑ |
| F20 | Workshop page script | F19 | L | 12 | ☑ |
| F21 | Release pipeline | — | S | 19 (assets) | ☑ |
| F22 | QMM self-update (Velopack + notify-only) | F18, F28 | M | 19, 20 | ☑ |
| F23 | NovaWindows E2E spike | — | S | — | ☑ |
| F24 | E2E flows | F23, F08, F13, F15, F19 | M | — | ☑ |
| F25 | Heroic verification on real Linux | F04 | S | 15 | ☑ (from source; real-machine run open) |
| F26 | CI speed-ups | repo public | S | — | ☑ |
| F27 | Windows acceptance run | all | M | 1–14, 16–28 | ☐ |
| F28 | Velopack packaging spike and release integration | F21 | M | 19 (packages) | ☑ |

## Open items placed in this plan

| Item | Where |
| --- | --- |
| Logging implementation | F03 |
| ~~macOS `.app` bundle in `release.yml`~~ | F21 built it; removed with macOS (ADR 0009) |
| NovaWindows E2E spike | F23 (then F24) |
| Heroic paths on Linux | F04 implements from the spec; F25 verifies on a real machine |
| CI speed-ups after the repo goes public | F26 |
| ~~Native macOS build of Quasimorph: unverified~~ | Closed: no native build, macOS dropped (ADR 0009) |
| Game behaviour with a mod missing from `Order` | F10 writes `Order` itself; F27 observes and records it in the spec |
| ~~GitHub repo for acceptance test 25~~ | Closed: `NBKRedSpy/QM_SortToTabs` (maintainer, 2026-11-29) |
| "Required items" selector on Steam detail pages | F20 (inspect the live page, don't guess) |

---

## Feature briefs

Every brief assumes the thread first reads `CLAUDE.md` (binding engineering rules) and the named sections of `docs/spec.md`. The standard rules are repeated at the end of each brief so it can be pasted alone.

### F01 — Core infrastructure

**Goal:** the abstractions every later feature depends on, so nothing touches the real file system, clock, processes or HTTP directly.

**Spec:** Stack; Platform specifics (App data row); Command line (`--app-data`); QMM self-update (last bullet: `schemaVersion`). CLAUDE.md: SOLID (D), Machine-agnostic code, Tests.

**Scope:**
- `IFileSystem` (QMM.Core), with a real implementation. Decide in the plan whether to wrap `System.IO.Abstractions` (MIT) or write a thin own interface; either way the fake lives in `QMM.Tests.Common`.
- `IClock` (UTC), `IProcessRunner` (start, stream stdout/stderr lines, exit code, cancellation), `IHttpClientFactory` registration with a named client and a `User-Agent`.
- `IAppDataPaths` in QMM.Platform: `<AppData>` per OS (Windows `%LOCALAPPDATA%\QMM`, Linux `$XDG_DATA_HOME/qmm` with the `~/.local/share` default, macOS `~/Library/Application Support/QMM`), overridden by `--app-data`. Named sub-paths: `settings.json`, `state.json`, `queue.json`, `logs/`, `staging/`, `trash/`, `update/`, `webview/`, `steamcmd/`. One implementation per OS, chosen in the composition root.
- `IJsonFileStore<T>`: load and save with `schemaVersion: 1`, atomic write (temp file, then replace), a migration hook for future versions, and a clear error for corrupt files (keep the corrupt file as `.corrupt-<utc>`, don't overwrite it silently).
- Move the composition root to per-feature `AddQmmXxx()` extension methods (see "Parallel work").
- Fakes and builders in `QMM.Tests.Common`: in-memory file system, fixed clock, scripted process runner, `HttpMessageHandler` stub.

**Out of scope:** settings (F02), logging (F03).

**Acceptance:** `--app-data <temp>` routes every path under the temp folder; on each OS the default `<AppData>` matches the spec table; a crash during save leaves the previous file intact; a file with a newer `schemaVersion` than known is refused without being overwritten.

**Tests:** unit (path resolution per OS with fake environment, store round-trip, migration hook, corrupt file handling via the fake file system); integration (atomic replace on a real temp folder).

**Brief:** Implement F01 "Core infrastructure" from `claude-working-directory/plans/001-features.md` in the QMM repository (`Yuri1986/Quasimorph-Mod-Manager`). Read CLAUDE.md and the spec sections named in that entry first. Add `IFileSystem`, `IClock`, `IProcessRunner`, the named `HttpClient`, per-OS `IAppDataPaths` honouring `--app-data`, and a versioned atomic `IJsonFileStore<T>`, with fakes in `QMM.Tests.Common`, and move service registration to per-feature `AddQmmXxx()` extension methods. Standard rules: work in a worktree on `feature/f01-core-infrastructure`; write `plans/101-core-infrastructure.md` first and `reports/101-core-infrastructure.md` at the end; follow the definition of done in CLAUDE.md (zero warnings, `dotnet format --verify-no-changes --severity info`, tests for new code, no unapproved SOLID exception, spec updated if behaviour changes); tick F01 in `plans/001-features.md`; open a PR.

### F02 — Settings

**Goal:** typed, validated settings stored only in `<AppData>/settings.json`, readable everywhere through `IOptionsMonitor<T>`.

**Spec:** Settings, auto-detection and first run → Settings (the table and the layering rules).

**Scope:**
- `QmmSettings` model with every row of the settings table, `SettingKey` enum, defaults compiled in.
- Configuration layering: defaults → `<AppData>/settings.json` → `QMM_` environment variables → command line. No `appsettings.json` next to the executable.
- `ISettingsStore` that writes `settings.json` (through `IJsonFileStore`), so `IOptionsMonitor` reloads.
- One validator per setting (`ISettingValidator`), returning valid / invalid with a human-readable reason that names the setting and path (`"Mods folder: <path> doesn't exist"`). Validators use `IFileSystem`, so they run in unit tests. The "offer to create the mods folder" action is exposed here, the UI comes in F08.
- `ISettingsValidationService.Validate(params SettingKey[])` for the guard (F07).
- The GitHub token is **not** stored in plain `settings.json`; F17 adds protected storage. F02 only reserves the setting as "set / not set".

**Out of scope:** detection (F04), settings UI (F08), the guard (F07).

**Acceptance:** each validator rule in the table has a passing and a failing test; settings survive a restart; an environment variable `QMM_...` overrides the file; unknown keys in `settings.json` are kept on save.

**Tests:** unit (validators with the fake file system, layering order, round-trip); integration (real temp `settings.json` reload through `IOptionsMonitor`).

**Brief:** Implement F02 "Settings" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "Settings" section first. Build the settings model for every row of the settings table, the configuration layering (defaults, `<AppData>/settings.json`, `QMM_` env vars, command line), `ISettingsStore`, one validator per setting with human-readable reasons, and `ISettingsValidationService` for the later guard. Depends on F01 (merged). Standard rules: worktree on `feature/f02-settings`; `plans/102-settings.md` first, `reports/102-settings.md` at the end; CLAUDE.md definition of done; tick F02 in the index; open a PR.

### F03 — Logging

**Goal:** the spec's logging behaviour, with every class logging through an injected `ILogger<T>`.

**Spec:** Logging (all of it); Settings table (log rows). CLAUDE.md: Logging.

**Scope:**
- Serilog configured in the composition root with `new LoggerConfiguration()` and `AddSerilog(logger, dispose: true)`. No static `Log.Logger`.
- File name `qmm-<yyyyMMdd>T<HHmmss>Z.log` per start; rollover `_001`, `_002` at the size limit; retention cleanup at startup that only deletes `qmm-*.log` older than the retention and never the current run's files. Check whether Serilog's own rolling naming can produce exactly this pattern; if not, write a small injected sink or file-path provider and document it in the plan.
- Entry format: ISO 8601 with offset, level, category, message, exception.
- First entries: version, OS, RID, .NET version, effective settings with the token shown only as set / not set.
- Unhandled exceptions on the UI thread, `TaskScheduler.UnobservedTaskException` and `AppDomain.UnhandledException` logged as `Error`/`Critical`, flushed before exit.
- Fallback to `<AppData>/logs`, then no file, never blocking startup; status-bar note hook for F06.
- Log level changes apply at once (`LoggingLevelSwitch` driven by `IOptionsMonitor`); folder and size apply next start.
- An in-memory sink or observable that F06's log pane can subscribe to.

**Out of scope:** the log pane UI (F06), "Open log folder" menu item (F08).

**Acceptance:** the integration tests below; a secret placed in the settings never appears in a log file.

**Tests:** unit with `FakeLogger` for the start-up entries and redaction; integration in a temp folder for naming, rollover, retention (files with old timestamps, a non-matching file that must survive), fallback when the folder is read-only.

**Brief:** Implement F03 "Logging" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md "Logging" and the spec's "Logging" section first. Configure Serilog in the composition root behind `ILogger<T>`, with one file per start named by UTC start time, `_001` size rollover, retention cleanup, first-entry environment info with secrets redacted, unhandled-exception logging, the fallback chain, live log-level changes, and an observable feed for the future log pane. Depends on F02 (merged). Standard rules: worktree on `feature/f03-logging`; `plans/103-logging.md` first, `reports/103-logging.md` at the end; CLAUDE.md definition of done; tick F03 in the index; open a PR.

### F04 — Game and game-data folder detection

**Goal:** detectors that return candidate folders for the game and the game data folder on each OS.

**Spec:** Auto-detection (game folder, game data folder); Verified facts (GOG product ID, `goggame-1429058266.info`).

**Scope:**
- `IGameLocator` and `IGameDataLocator` in QMM.Platform, one implementation per OS, each returning zero or more candidates with where they came from.
- Windows: both GOG registry keys (through an injected `IRegistryReader` wrapping `Microsoft.Win32.Registry`), then the common folders on every fixed drive (`IDriveEnumerator`). Game data: LocalLow path.
- Linux: Heroic `installed.json` (native and Flatpak locations), app name `1429058266`; `~/Games/Heroic/Quasimorph`, `~/GOG Games/Quasimorph`; game data from Heroic's per-game `winePrefix`, searching `drive_c/users/*/`; Unity's native default as a further candidate.
- macOS: `/Applications/Quasimorph.app`, `~/Applications`; Unity's native default for game data. Handle "no native build" by returning no candidate.
- A detection failure is "no candidates", never an exception surfaced to the user (log a warning).
- Recorded fixture files for Heroic JSON (written from the spec's description, clearly marked unverified until F25).

**Out of scope:** the wizard UI (F08); verifying Heroic on a real machine (F25).

**Acceptance:** spec test 1 (detection part) on the Windows fakes; test 15 (detection part) on Linux fixtures; malformed Heroic JSON yields no candidates and one warning.

**Tests:** unit with fake registry, fake drives and fixture files in a fake file system. No real registry or home folder in tests.

**Brief:** Implement F04 "Game and game-data folder detection" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "Auto-detection" and "Verified facts" sections first. Add per-OS `IGameLocator` and `IGameDataLocator` implementations in QMM.Platform that return candidates (GOG registry and common folders on Windows, Heroic native/Flatpak and Wine prefixes on Linux, `.app` locations on macOS), with registry and drives behind injected interfaces and Heroic fixtures marked unverified. Depends on F01 (merged). Standard rules: worktree on `feature/f04-game-detection`; `plans/104-game-detection.md` first, `reports/104-game-detection.md` at the end; CLAUDE.md definition of done; tick F04 in the index; open a PR.

### F05 — Trash, process detection, shell open

**Goal:** the remaining per-OS services: send to trash, detect the running game, open folders and URLs.

**Spec:** Platform specifics (Trash, Game running, Open folder / URL rows; trash fallback); Rules 4–5.

**Scope:**
- `ITrash` per OS: Windows Recycle Bin (P/Invoke `SHFileOperation` with `FOF_ALLOWUNDO`, or `Microsoft.VisualBasic.FileIO` if it works in a single-file trimmed publish; decide in the plan), Linux `gio trash` then the freedesktop spec, macOS Finder via `osascript`. A shared fallback that moves to `<AppData>/trash/<utc timestamp>/` and reports where. Never hard-delete.
- `IGameProcessDetector` per OS, using the "Game process names" setting: Windows process name; Linux native process or `/proc/*/cmdline` containing `Quasimorph.exe`; macOS process name or `Quasimorph.exe` in arguments. `/proc` and the process list behind injected readers.
- `IShellLauncher`: open folder, open URL in the system browser (`explorer`, `xdg-open`, `open`), through `IProcessRunner`.
- P/Invoke: see "SOLID questions to settle up front". Don't write the `static partial` declarations until the maintainer has confirmed.

**Out of scope:** the guard that uses the detector (F07).

**Acceptance:** spec test 10 (trash part) on the real file system per OS in CI; the fallback is used when the platform trash fails; detection finds a Wine process from a fixture `/proc` tree.

**Tests:** unit (detector logic with fake process lists and `/proc` fixtures, fallback logic); integration per OS (real trash of a temp folder where the CI runner supports it; mark as skipped with a reason where it doesn't, for example no `gio` in Docker).

**Brief:** Implement F05 "Trash, process detection, shell open" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "Platform specifics" section and Rules 4–5 first. Add per-OS `ITrash` with the `<AppData>/trash/<timestamp>` fallback, `IGameProcessDetector` (including Wine/Proton via `/proc` cmdline on Linux), and `IShellLauncher`. Check that the maintainer has confirmed P/Invoke `static partial` declarations as allowed (see the plan) before writing them. Depends on F01 (merged). Standard rules: worktree on `feature/f05-platform-services`; `plans/105-platform-services.md` first, `reports/105-platform-services.md` at the end; CLAUDE.md definition of done; tick F05 in the index; open a PR.

### F06 — App shell

**Goal:** the main window frame that every UI feature plugs into.

**Spec:** Application menu; Guard (banner wording); Startup sequence (status-bar note); Log pane.

**Scope:**
- Full menu from the spec, every item bound to a command on `MainWindowViewModel`; unimplemented ones disabled with a "coming in Fnn" tooltip. Each item gets an `AutomationProperties.AutomationId`.
- `IDialogService` (message, error with buttons, confirm, custom view model dialogs), `IWindowService`/navigation for secondary windows, `IFilePickerService` wrapping `IStorageProvider`.
- Status bar with a note area; setup banner component bound to a view model property (filled by F07).
- Log pane that shows the F03 feed live.
- Main content area as a placeholder region for the library (F14) and queue (F13).
- Headless UI test helpers for dialogs: a fake `IDialogService` that records calls.

**Out of scope:** the guard logic (F07), settings window (F08).

**Acceptance:** all menu items present with AutomationIds; dialogs are asserted in view model tests, not shown; a log entry appears in the log pane.

**Tests:** view model unit tests; headless UI tests for the menu tree and the log pane; one golden screenshot of the empty main window per OS.

**Brief:** Implement F06 "App shell" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md "UI testing" and the spec's "Application menu", "Log pane" and guard banner text first. Build the full menu with stub commands and AutomationIds, `IDialogService`, window navigation, `IFilePickerService`, the status bar, the setup banner placeholder and the live log pane bound to the F03 feed, with headless tests and a golden screenshot. Depends on F03 (merged). Standard rules: worktree on `feature/f06-app-shell`; `plans/106-app-shell.md` first, `reports/106-app-shell.md` at the end; CLAUDE.md definition of done; tick F06 in the index; open a PR.

### F07 — Operation guard

**Goal:** one gate that every mod-changing command passes before it runs.

**Spec:** Guard: refuse to run without the settings a feature needs; Rules 5–6.

**Scope:**
- `IOperationGuard.EnsureAsync(params SettingKey[])`, plus an option to require "game not running" (spec Rule 5). Returns proceed / refused; when refused it shows the error dialog listing each failing setting with its reason, with "Open settings" and "Close".
- An `OperationRequirements` catalogue (scan, install, update, enable/disable, reorder, remove, download queue, launch, load-failure panel → settings and game-running flag), so commands declare a name, not a list.
- ⚠ marker and tooltip for commands whose settings are currently invalid; commands stay enabled.
- The setup banner: "Setup incomplete: <list>. [Open settings]", recomputed on settings change.
- An "operation in progress" tracker (used later by self-update, F22).

**Out of scope:** the settings window that "Open settings" opens (F08; until then it opens a placeholder).

**Acceptance:** the mechanism behind spec tests 2, 3, 4 and 11: with a failing setting or the game running, the command doesn't start and the dialog names the setting; nothing on disk changes.

**Tests:** unit (guard with fake validators and fake detector, catalogue completeness against the menu commands); view model tests for markers and banner.

**Brief:** Implement F07 "Operation guard" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "Guard" section and Rules 5–6 first. Add `IOperationGuard.EnsureAsync`, the requirements catalogue per operation, the game-running check, the error dialog with "Open settings"/"Close", ⚠ markers on commands, the setup banner, and an operation-in-progress tracker. Depends on F02, F05, F06 (merged). Standard rules: worktree on `feature/f07-operation-guard`; `plans/107-operation-guard.md` first, `reports/107-operation-guard.md` at the end; CLAUDE.md definition of done; tick F07 in the index; open a PR.

### F08 — Settings window, first-run wizard, Game and Help menus

**Goal:** the user can set up QMM on first run and change settings later.

**Spec:** First-run wizard; Settings window; Application menu (File, Game, Help items); Settings table.

**Scope:**
- First-run wizard: shown when `settings.json` is missing or a required setting is invalid; runs every detector; ✓ / ⚠ (pick) / ✗ per setting; folder picker and "Detect again"; live validation; "Finish" and "Skip for now". The SteamCMD step is a placeholder that F11 fills.
- Settings window: every setting, live validation, "Detect again", "Run first-run wizard", "Open mods folder", "Open game data folder", "Launch game".
- Menu actions: File → Settings / Run first-run wizard; Game → Launch game (Launch command setting, guarded), Open mods folder, Open game data folder; Help → Open log folder, About (version, repository link, license). "Check for QMM updates" stays a stub until F22.
- Offer to create a missing mods folder.

**Out of scope:** SteamCMD download (F11), GitHub token storage (F17).

**Acceptance:** spec test 1 (wizard part, with fake detectors); test 2 (skip path: settings saved partially, banner shows).

**Tests:** view model tests for wizard state transitions and validation; headless UI tests for the wizard and the settings window; E2E later covers the real flow (F24).

**Brief:** Implement F08 "Settings window, first-run wizard, Game and Help menus" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "First-run wizard", "Settings window", "Application menu" and settings table first. Build the wizard (detectors, ✓/⚠/✗, pickers, Detect again, Finish/Skip, a placeholder SteamCMD step), the settings window, and the File/Game/Help menu actions except QMM update checks. Depends on F04 and F07 (merged). Standard rules: worktree on `feature/f08-settings-ui`; `plans/108-settings-ui.md` first, `reports/108-settings-ui.md` at the end; CLAUDE.md definition of done; tick F08 in the index; open a PR.

### F09 — Library core

**Goal:** read the mods folder into a model of installed mods.

**Spec:** Verified facts (mod layout, folder names, case-insensitive mods folder); Manifest; Library view (ID detection, sources); Mod sources and identity; Rules 1 (state); Platform specifics (folder-name sanitizing).

**Scope:**
- `ModManifest` parser (`System.Text.Json`, unknown fields ignored, invalid JSON reported as a problem, not an exception).
- `IModsFolderResolver`: `<game>/mods` matched case-insensitively, or the override.
- `IModScanner`: one entry per folder with manifest, folder, detected source and ID.
- Workshop ID detection: state first, then `^(\d{6,12})( |$)`; otherwise Manual.
- `IModStateStore` over `<AppData>/state.json`: entries keyed by folder, with the source union from the spec (`workshop`, `github`, `archive`, `manual`), `timeUpdated`, `installedAt`.
- `IFolderNameSanitizer`: Windows-invalid characters on every OS, trailing dots and spaces, Unicode kept, 60-character title truncation helper.
- `IProblemDetector` (Core only): missing dependency, duplicate UniqueModName, loads before its dependency (given an order), missing or invalid manifest.

**Out of scope:** UI (F14), modprefs (F10), Player.log (F15).

**Acceptance:** spec test 1 (listing part): `"<id> <Title>"` folders show IDs, plain names show Manual; the MCM duplicate case from test 6 is detected in a fixture.

**Tests:** unit only, with fixture manifests in a fake file system: parser edge cases, regex, sanitizer table tests, problem detection.

**Brief:** Implement F09 "Library core" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "Verified facts", "Manifest", "Library view", "Mod sources and identity" and Rule 1 first. Add the manifest parser, case-insensitive mods-folder resolution, the scanner, Workshop ID detection, the `state.json` store with the four source kinds, the folder-name sanitizer and the problem detector, all in QMM.Core with unit tests. Depends on F01 and F02 (merged). Standard rules: worktree on `feature/f09-library-core`; `plans/109-library-core.md` first, `reports/109-library-core.md` at the end; CLAUDE.md definition of done; tick F09 in the index; open a PR.

### F10 — Install pipeline, modprefs store, Remove

**Goal:** one source-agnostic install path and a safe remove, both writing the game's load order.

**Spec:** Install path (steps 2–9); Rules 2–4; Game data folder (modprefs.json); Writing `modprefs.json`; Remove; Mod sources and identity (duplicate rule).

**Scope:**
- `IModInstaller` taking a staging source folder plus source metadata: find the mod root (root or single wrapped subfolder), validate the manifest, choose the target folder (tracked → adopt existing → new, using the naming setting), duplicate check through an injected `IDuplicateResolver` (replace / keep both / cancel; UI dialog in the App), safe swap via `<target>.qmm-tmp` / `.qmm-old` with rollback, copy back user files the new version lacks (logged), record state.
- `IModPrefsStore`: read and write `modprefs.json` keeping unknown keys, timestamped backup (`modprefs.json.qmm-<yyyyMMdd-HHmmss>.bak`, keep the last 10), atomic write. Append to `Order` on install; warn if the game data folder isn't set but still install.
- Startup cleanup of leftover `.qmm-tmp` / `.qmm-old` folders.
- `IModRemover`: confirm (manual mods too), trash the folder, remove from `Order` and `Disabled`, remove state.
- `IModSource` abstraction (Workshop, GitHub, Archive implement it later) so the installer never changes for a new source.
- Mods → Remove wired in the shell with the guard.

**Out of scope:** downloading (F11, F13), archive extraction (F16), the library view (F14).

**Acceptance:** spec test 7 (keep `config.txt` across a reinstall, through a direct installer call), test 10 (remove: trash plus `Order`/`Disabled` cleanup); a failure mid-swap leaves the old folder intact; never writes outside the mods folder, `<AppData>` and `modprefs.json`.

**Tests:** unit for naming decisions and duplicate rules; integration on real temp folders for the safe swap, rollback (inject a failing rename), user-file preservation, backups and their rotation, atomic write.

**Brief:** Implement F10 "Install pipeline, modprefs store, Remove" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "Install path", "Rules", "Game data folder", "Enable, disable and load order" (writing modprefs) and "Remove" sections first. Build the source-agnostic `IModInstaller` (mod root, target naming, duplicate resolver, safe swap with rollback, user-file preservation, state), `IModPrefsStore` with backups and atomic writes, startup cleanup of leftovers, `IModRemover`, and the `IModSource` abstraction. Depends on F05, F07, F09 (merged). Standard rules: worktree on `feature/f10-install-pipeline`; `plans/110-install-pipeline.md` first, `reports/110-install-pipeline.md` at the end; CLAUDE.md definition of done; tick F10 in the index; open a PR.

### F11 — SteamCMD

**Goal:** QMM's own SteamCMD, bootstrapped and driven for batched anonymous downloads.

**Spec:** SteamCMD; Platform specifics (SteamCMD download row, Linux 32-bit hint); First-run wizard step 3; Log pane.

**Scope:**
- `ISteamCmdFlavour` per OS (archive URL, executable name, chmod on Linux/macOS).
- `ISteamCmdBootstrapper`: download with progress and cancellation, extract, chmod, run `+quit` once.
- `ISteamCmdClient.DownloadAsync(ids)`: one batched `+login anonymous +workshop_download_item 2059170 <id> ... +quit` call, streamed output to the log pane, parse only `Success. Downloaded item <id> to "<path>"` and `ERROR! Download item <id> failed (<reason>)`; a missing result line is a failure; use the reported path.
- Linux missing-library detection → the distro hint, not a stack trace.
- Fill the wizard's SteamCMD step and a "Download SteamCMD" action in Settings.

**Out of scope:** the queue (F13).

**Acceptance:** spec test 1 (bootstrap part); test 4 (deleted SteamCMD folder → guard dialog on "Download queue" is F07's job; F11 makes the validator detect it); test 15 (hint part, from a recorded error output).

**Tests:** unit with recorded SteamCMD output (success, error, missing line, localized noise); integration with a fake `steamcmd` script on the PATH-free scripted process runner; one `[Category("Live")]` test that bootstraps and downloads `3348894966` for real.

**Brief:** Implement F11 "SteamCMD" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "SteamCMD" section, the SteamCMD row of "Platform specifics" and the wizard's step 3 first. Add per-OS `ISteamCmdFlavour`, the bootstrapper (download, extract, chmod, `+quit`), the batched anonymous `ISteamCmdClient` that parses only the English result lines, the Linux 32-bit library hint, and the wizard/Settings download step, with recorded-output tests and one Live test. Depends on F08 (merged). Standard rules: worktree on `feature/f11-steamcmd`; `plans/111-steamcmd.md` first, `reports/111-steamcmd.md` at the end; CLAUDE.md definition of done; tick F11 in the index; open a PR.

### F12 — Steam Web API client

**Goal:** keyless access to Workshop item and collection details.

**Spec:** Steam Web API; Toolbar "Add to queue" (consumer_app_id check).

**Scope:**
- `IWorkshopApiClient.GetDetailsAsync(ids)` (batches of 100, form-encoded POST, `result`, `title`, `time_updated`, `file_size`, `consumer_app_id`, `preview_url`), `GetCollectionChildrenAsync(id)`.
- Timeouts, one retry, typed errors (network, non-OK result, wrong app) instead of exceptions leaking to the UI.
- Recorded responses as fixtures (trimmed, no third-party descriptions).

**Out of scope:** the UI that uses it (F13, F18, F19).

**Acceptance:** 250 IDs make three calls; an item for another app is rejected; a timeout is retried once and then reported.

**Tests:** unit with the `HttpMessageHandler` stub; integration with recorded-HTTP replay; one Live test against the real API.

**Brief:** Implement F12 "Steam Web API client" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "Steam Web API" section first. Add `IWorkshopApiClient` for `GetPublishedFileDetails` (batches of 100) and `GetCollectionDetails`, with timeouts, one retry, typed errors, the app ID check, recorded-response fixtures and one Live test. Depends on F01 (merged). Standard rules: worktree on `feature/f12-workshop-api`; `plans/112-workshop-api.md` first, `reports/112-workshop-api.md` at the end; CLAUDE.md definition of done; tick F12 in the index; open a PR.

### F13 — Download queue, Add by ID/URL, collections

**Goal:** the user adds Workshop mods by ID or URL and installs them from a persistent queue. First end-to-end install.

**Spec:** Adding mods (by ID or URL, collections); Download queue; Install path steps 1, 3, 6, 8, 9; Workshop `IModSource`.

**Scope:**
- `IModInputClassifier`: Workshop IDs and URLs, GitHub URLs (classified, queued only once F17 lands; until then rejected with "GitHub support is coming"), everything else rejected with a reason. Multi-line and comma-separated.
- `IDownloadQueue` persisted to `<AppData>/queue.json`: entries with status badges (Queued / Installed / Update available / Failed), duplicate add is a notice, installed entries leave, failed stay.
- Queue panel in the main window: context-menu remove, "Clear", "Download queue" (guarded), double-click opens the item page (system browser until F19).
- Workshop source: details via F12 (title, `time_updated`, app check), batch download via F11, install via F10, record the baseline, delete SteamCMD's copy after state is written.
- Collections: expand via F12, offer "Add all" / "Add missing only".
- Missing dependencies after install: warn (Required items come with F20).
- Add by ID/URL dialog from the Mods menu.

**Out of scope:** GitHub entries (F17), the browser (F19).

**Split (maintainer, 2026-11-29):** F13a = the classifier, the persistent queue and its panel, the Workshop `IModSource` and the Add by ID/URL dialog (spec tests 5 and 6; plan `plans/113-download-queue.md`). F13b = collection expansion with "Add all" / "Add missing only" (spec test 14), added inside `IAddToQueueWorkflow` before the items are resolved, so the queue only ever holds items. F17 and F19 can start on F13a; F19's toolbar on collection pages needs F13b.

**Acceptance:** spec test 5 (installs as `mods/3348894966 Double Backpack Size/`, appended to `Order`; the in-game check is part of F27), test 6 (duplicate warning against a manual `MCM`), test 14 (collection choice).

**Tests:** unit (classifier table, queue rules, Workshop source with fakes); view model tests (dialog, panel); integration (full install from a fake SteamCMD output folder into a temp game folder); Live test for test 5 without the in-game part.

**Brief:** Implement F13 "Download queue, Add by ID/URL, collections" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "Adding mods", "Download queue" and "Install path" sections first. Add the input classifier, the persistent queue with status badges, the queue panel, the Workshop `IModSource` that ties the Steam API (F12), SteamCMD (F11) and the installer (F10) together, collection expansion with "Add all"/"Add missing only", and the Add by ID/URL dialog. Depends on F10, F11, F12 (merged). Standard rules: worktree on `feature/f13-download-queue`; `plans/113-download-queue.md` first, `reports/113-download-queue.md` at the end; CLAUDE.md definition of done; tick F13 in the index; open a PR.

### F14 — Library view and Problems panel

**Goal:** the main window lists every mod with its source, status and problems.

**Spec:** Library view (main window).

**Scope:**
- Library list: thumbnail, title, UniqueModName, source with ID or `owner/repo`, enabled state (read-only until F15), load position, status, dependencies.
- Status values that exist so far (Up to date / Unknown baseline / Not updatable / Disabled); the update-related ones are filled by F18 and F17.
- Problems panel from F09's detector; duplicate UniqueModName offers "keep one" (removes the other through F10's remover).
- Refresh (menu and startup scan), guarded by the scan requirement.

**Out of scope:** enable/disable and ordering (F15), load failures (F15), update statuses (F18).

**Acceptance:** spec test 1 (listing), test 6 (duplicate shown in the Problems panel with "keep one").

**Tests:** view model tests; headless UI tests with fixture mods; golden screenshot of the library with fixtures per OS.

**Brief:** Implement F14 "Library view and Problems panel" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md "UI testing" and the spec's "Library view" section first. Build the library list (thumbnail, title, UniqueModName, source, enabled, position, status, dependencies), the Problems panel with "keep one" for duplicates, and the guarded Refresh, with view model, headless and golden-screenshot tests. Depends on F07 and F09 (merged). Standard rules: worktree on `feature/f14-library-view`; `plans/114-library-view.md` first, `reports/114-library-view.md` at the end; CLAUDE.md definition of done; tick F14 in the index; open a PR.

### F15 — Enable/disable, load order, auto-sort, load failures

**Goal:** the user controls which mods load and in what order, and sees why a mod failed.

**Spec:** Enable, disable and load order (all); Application menu (Auto-sort, Clean up mod list).

**Scope:**
- Enable/disable checkbox writing `Disabled` through F10's `IModPrefsStore` (guarded: game data folder, game not running).
- Drag-and-drop load order writing `Order`.
- Auto-sort: stable topological sort, cycles reported, not guessed.
- "Clean up mod list": removes `Order`/`Disabled` entries for missing mods, only on click.
- `IPlayerLogParser`: `Failed init mod in Mods\<folder>` lines with the log timestamp, shown next to the mod.

**Out of scope:** anything that installs.

**Acceptance:** spec test 2 (with no game data folder these show the guard dialog and change nothing), test 8 (disable writes `Disabled` plus a backup; in-game check in F27), test 9 (auto-sort moves `Crynano_ModConfigMenu` before `blvcknwh1te_QM_MCM_IngameMenu`).

**Tests:** unit (topological sort including cycles and stability, Player.log parser with fixture lines); view model tests (reorder, guard); headless drag-and-drop test if Avalonia.Headless supports it, otherwise reorder through commands with move-up/down as an accessible alternative.

**Brief:** Implement F15 "Enable/disable, load order, auto-sort, load failures" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "Enable, disable and load order" section first. Add the guarded enable/disable checkbox and drag-and-drop order writing `modprefs.json` through the existing `IModPrefsStore`, a stable topological auto-sort that reports cycles, the "Clean up mod list" action, and the Player.log load-failure parser and panel. Depends on F10 and F14 (merged). Standard rules: worktree on `feature/f15-load-order`; `plans/115-load-order.md` first, `reports/115-load-order.md` at the end; CLAUDE.md definition of done; tick F15 in the index; open a PR.

### F16 — Archive and folder import

**Goal:** install mods from `.zip`, `.tar.gz`, `.tgz` or an unpacked folder, safely.

**Spec:** From archive; Mod sources and identity (archive); From GitHub (trust notice).

**Scope:**
- `IArchiveExtractor` into `<AppData>/staging/<guid>/` with zip-slip protection (escaping paths, absolute paths, symlinks), 2 GB and 50,000-entry caps; `.7z`/`.rar` rejected with the spec's message. `System.IO.Compression` and `System.Formats.Tar` only.
- "Add folder": copy, never move.
- Mod root discovery at any depth, skipping nested roots; selection list with checkboxes when there are several.
- Archive `IModSource`: target name = sanitized UniqueModName with `-2` suffixes; source `archive` with `fileName`, `sha256`, `importedAt`; duplicate prompt warns when replacing a `workshop`/`github` mod.
- Drop a file on the main window; Mods → Add from archive / Add folder.
- One-time trust notice (stored in settings or state).
- Staging deleted on success and failure.

**Acceptance:** spec tests 21, 22, 23, 24.

**Tests:** unit (path checks, root discovery); integration with generated archives in temp folders (crafted `../evil.txt`, symlink entry, oversized entry count with a small cap injected for the test, nested mods, tar.gz); headless drop test if feasible.

**Brief:** Implement F16 "Archive and folder import" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "From archive" section and the trust notice under "From GitHub" first. Add the safe extractor (zip-slip, symlinks, size and entry caps, `.7z`/`.rar` rejection), "Add folder", mod-root discovery with a multi-select list, the archive `IModSource` (UniqueModName folder names with `-2` suffixes), drag-and-drop on the main window, the one-time trust notice and staging cleanup. Depends on F10 (merged). Standard rules: worktree on `feature/f16-archive-import`; `plans/116-archive-import.md` first, `reports/116-archive-import.md` at the end; CLAUDE.md definition of done; tick F16 in the index; open a PR.

### F17 — GitHub source

**Goal:** install mods from GitHub release archives through the queue.

**Spec:** From GitHub (all); Mod sources and identity (github); Download queue (GitHub entries).

**Scope:**
- `IGitHubReleaseClient`: latest or by tag, drafts skipped, pre-releases per mod, `ETag`/`If-None-Match` stored per repository, 403/429 → "rate limit reached, try again after <reset time>".
- Asset choice: one archive → use it; several → ask once and remember `assetPattern` (version numbers to wildcard); none → offer `zipball_url` with the "needs building" warning and failure text.
- Download with progress into staging, then the F16 extraction and root discovery, then F10.
- Pinned installs from `.../releases/tag/<tag>`.
- GitHub token storage: DPAPI on Windows, a `0600` file in `<AppData>` on Linux/macOS, behind `ISecretStore`; Settings field shows set / not set; never logged.
- Queue entries with GitHub icon, `owner/repo`, tag, asset name; F13's classifier stops rejecting GitHub URLs.
- Propose two or three real Quasimorph mod repositories that publish release archives for spec test 25, and ask the maintainer to pick one.

**Out of scope:** the update check (F18).

**Acceptance:** spec tests 25 (install part), 26, 27, 28 (pinned recorded correctly).

**Tests:** unit (asset pattern derivation and matching, rate-limit handling, ETag flow); integration with recorded GitHub API responses and a local test archive; Live test against the chosen repository.

**Brief:** Implement F17 "GitHub source" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "From GitHub" section first. Add the GitHub releases client (ETag, rate-limit message), asset selection with a remembered `assetPattern`, the zipball fallback with its warning, pinned tags, protected token storage behind `ISecretStore`, the GitHub `IModSource` reusing archive extraction and the installer, and GitHub queue entries. Propose real repositories for spec acceptance test 25 and ask the maintainer to pick. Depends on F13 and F16 (merged). Standard rules: worktree on `feature/f17-github-source`; `plans/117-github-source.md` first, `reports/117-github-source.md` at the end; CLAUDE.md definition of done; tick F17 in the index; open a PR.

### F18 — Mod updates and startup sequence

**Goal:** outdated mods are found at startup and from the menu, and updated through the install path.

**Spec:** Startup sequence; Mod updates; Library view (statuses).

**Scope:**
- `IModUpdateChecker`: one batched Workshop details call; one GitHub request per repository with ETag; pinned, archive and manual skipped.
- Startup dialog (only when something is outdated): checkboxes ticked by default, title, source, dates, change-notes link; "Update selected", "Update all", "Not now".
- Unknown baseline: library status, per-mod "Sync", Mods → Sync all unknown.
- Mods → Check for mod updates; per-mod "Update"; Mods → Update all. All guarded.
- `IStartupSequence`: settings check → (self-update hook, filled by F22) → mod update check, without blocking the UI; startup network failures are quiet (log plus status-bar note), menu-started ones show an error dialog; both startup checks can be turned off.
- Library statuses Update available / Removed from Workshop / Release missing / Pinned.

**Acceptance:** spec tests 7 (update path), 16, 17, 18, and 25 / 28 (update part).

**Tests:** unit (comparison rules, unknown-baseline exclusion, quiet vs loud failure); view model tests (dialog selection); integration with recorded API responses.

**Brief:** Implement F18 "Mod updates and startup sequence" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "Startup sequence" and "Mod updates" sections first. Add the Workshop and GitHub update checker, the startup update dialog, unknown-baseline Sync and Sync all, the menu checks and Update all, the non-blocking startup sequence with quiet startup failures and a hook for the self-update step, and the update-related library statuses. Depends on F13 and F17 (merged). Standard rules: worktree on `feature/f18-mod-updates`; `plans/118-mod-updates.md` first, `reports/118-mod-updates.md` at the end; CLAUDE.md definition of done; tick F18 in the index; open a PR.

### F19 — Workshop browser window

**Goal:** browse the Quasimorph Workshop inside QMM and add the current item with one toolbar button.

**Spec:** Workshop browser → Window and navigation; Toolbar "Add to queue"; Required items and Linux (Linux part). ADR 0002.

**Scope:**
- `IWorkshopWebView` with the Avalonia 12 `NativeWebView` implementation; a fake for headless tests.
- Window: toolbar (Back, Forward, Reload, Home, address bar, Browse all, Add to queue), queue panel docked right.
- Persistent profile in `<AppData>/webview/`; start page from settings.
- Navigation restriction to `steamcommunity.com`, others in the system browser; new-window requests in the same view; browser-started downloads cancelled.
- Page mode classification and ID extraction from the URL, including History API changes (URL-changed event, or a tiny script reporting `location.href` if the event doesn't fire; record which one in the report).
- Toolbar Add to queue: details call, app check, collection detection.
- Linux without WPE/WebKitGTK: explanation with packages; Add by ID keeps working.
- Double-click on a queue entry opens it here instead of the system browser.

**Out of scope:** in-page badges and Required items (F20).

**Acceptance:** spec test 12 (toolbar part), test 13 (browser works without the script).

**Tests:** unit (URL classification, navigation policy); view model tests with the fake web view; manual check on Windows recorded in the report, since the native view can't run headless.

**Brief:** Implement F19 "Workshop browser window" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md, ADR 0002 and the spec's "Workshop browser" sections on the window, navigation and toolbar first. Build `IWorkshopWebView` over Avalonia 12's `NativeWebView`, the browser window with toolbar and docked queue, the persistent profile, the `steamcommunity.com` navigation restriction, page-mode and ID detection including History API changes, the toolbar "Add to queue" with app and collection checks, and the Linux missing-engine message. Depends on F13 (merged). Standard rules: worktree on `feature/f19-workshop-browser`; `plans/119-workshop-browser.md` first, `reports/119-workshop-browser.md` at the end; CLAUDE.md definition of done; tick F19 in the index; open a PR.

### F20 — Workshop page script

**Goal:** in-page badges and Subscribe-button hiding as an optional layer that can break without breaking QMM.

**Spec:** In-page badges; Required items; Reference: RimSort (design only, no code). CLAUDE.md: UI testing layer 3.

**Scope:**
- `Assets/workshop.js`: idempotent setup flag; tiles on browse and hub pages; detail-page banner; injected `<style>` hiding Subscribe and "Install Steam"; debounced `MutationObserver` with a re-entrancy flag; JS → C# messages `{type, id, title, url}`; `window.qmmSetState({installed, queued})`; one warning when no tiles are found.
- C# side: inject per document or after navigation, validate IDs with `^\d{6,12}$`, push state after each navigation and each queue or library change.
- Required items: inspect the live detail page to find the selector, then offer to queue missing required items when a mod is added.
- `QMM.Tests.WebScript`: trimmed Steam page snapshots (structure only), Chromium and WebKit, assertions on badges, hidden buttons, observer re-run and messages.
- Nightly / weekly live job in `nightly.yml` running the same assertions against real Steam pages and opening an issue when markup changes.

**Acceptance:** spec test 12 (badges, Subscribe hidden, two mods queued and installed).

**Tests:** Playwright layer as above; unit tests for the C# message validation.

**Brief:** Implement F20 "Workshop page script" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md "UI testing" (layer 3) and the spec's "In-page badges" and "Required items" sections first; RimSort may be read for design ideas only, never copied (GPL-3.0). Write `Assets/workshop.js` (idempotent badges, detail banner, CSS hiding of Subscribe buttons, debounced observer, message bridge, `qmmSetState`), the C# injection and state push, Required items detection from the live page, Playwright tests on trimmed Steam snapshots in Chromium and WebKit, and the weekly live markup job that opens an issue. Depends on F19 (merged). Standard rules: worktree on `feature/f20-workshop-script`; `plans/120-workshop-script.md` first, `reports/120-workshop-script.md` at the end; CLAUDE.md definition of done; tick F20 in the index; open a PR.

### F21 — Release pipeline

**Goal:** a version tag produces a GitHub Release with all four builds, a macOS `.app` bundle and checksums.

**Spec:** Release pipeline; QMM self-update (asset names); Stack (macOS bundle decision).

**Scope:**
- macOS: publish into `QMM.app/Contents/MacOS/`, `Info.plist` (bundle ID, version from the tag, executable name), icon `.icns` in `Contents/Resources/`, ad-hoc `codesign --sign -`, zip as `QMM-<version>-osx-<arch>.zip`. Decide whether macOS stays single-file inside the bundle.
- App icon for all platforms (Windows `.ico` in the exe, Avalonia window icon). If there's no icon yet, add a simple placeholder and say so.
- `SHA256SUMS.txt` over all assets; tags with `-` become pre-releases; informational version equals the tag.
- Smoke tests run against each packaged output, including launching the bundle's executable on macOS.
- Dry run on a fork tag or a `workflow_dispatch` test mode that builds but doesn't publish.

**Acceptance:** a test tag on the real repository (with the maintainer's go-ahead, since a release is public) produces the five assets with names exactly as in the spec, and checksums verify.

**Tests:** the workflow itself; a small script test that checks asset names and the checksum file.

**Brief:** Implement F21 "Release pipeline" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md and the spec's "Release pipeline" and the asset list under "QMM self-update" first. Extend `.github/workflows/release.yml` to build a self-contained `QMM.app` bundle for both macOS architectures (Info.plist, icon, ad-hoc codesign), add an app icon, generate `SHA256SUMS.txt`, mark `-` tags as pre-releases, smoke-test each packaged output, and add a non-publishing dry-run mode. Ask the maintainer before pushing any real release tag. Depends on nothing. Standard rules: worktree on `feature/f21-release-pipeline`; `plans/121-release-pipeline.md` first, `reports/121-release-pipeline.md` at the end; CLAUDE.md definition of done; tick F21 in the index; open a PR.

### F22 — QMM self-update

**Goal:** QMM updates itself through Velopack when Velopack installed it, and tells users of any other copy that a new version exists (ADR 0007, decided by the maintainer on 2026-11-29).

**Spec:** QMM self-update; Startup sequence step 2; ADR 0007; the F28 report.

**Scope:**
- An `ISelfUpdateService` with two implementations chosen in the composition root by the install kind: Velopack (wraps `UpdateManager` behind QMM interfaces so view models can be tested) and notify-only (GitHub API check against `ProductInfo.UpdateRepository`, SemVer comparison, "Update now" opens the release page).
- Prompt with release notes, "Update now" / "Later"; Help → Check for QMM updates; progress and cancellation for Velopack downloads; "Updated to <version>" once after a restart.
- Pre-release setting as F28 settled it; rate limits as a failed check.
- Disabled while the operation-in-progress tracker (F07) is busy. Plugs into F18's startup sequence hook.

**Acceptance:** spec tests 19 and 20. Test 19 needs two real releases (`v0.1.0`, `v0.1.1`): ask the maintainer before tagging.

**Tests:** unit (install-kind selection, version comparison, notify-only opens the page and touches no file, quiet vs loud failures, guard blocking); manual test 19 recorded in the report.

**Brief:** Implement F22 "QMM self-update" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md, the spec's "QMM self-update" and "Startup sequence" sections, ADR 0007 and the F28 report first. Add an `ISelfUpdateService` (F28 already calls `VelopackApp.Build().Run()` in `Main`) with a Velopack implementation (behind QMM interfaces) and a notify-only implementation for manual installs, the update prompt and Help menu check, progress, the one-time "Updated to" note, wired into the startup sequence and blocked during other operations. Ask the maintainer before creating the real test releases for acceptance test 19. Depends on F18 and F28 (merged). Standard rules: worktree on `feature/f22-self-update`; `plans/122-self-update.md` first, `reports/122-self-update.md` at the end; CLAUDE.md definition of done; tick F22 in the index; open a PR.

### F23 — NovaWindows E2E spike

**Goal:** decide the Windows Appium driver before writing E2E tests.

**Spec / rules:** CLAUDE.md "UI testing" layer 4 (NovaWindows isn't documented for Avalonia; prove it first).

**Scope:**
- On `windows-latest` in GitHub Actions: install Appium 3 and `appium-novawindows-driver`, start the published QMM, find the File → Exit menu item (or another control) by `AutomationId`, click it, assert the app exits.
- If it fails, repeat with WinAppDriver and record why NovaWindows failed.
- Write an ADR (`docs/decisions/0005-windows-e2e-driver.md`) with the result; update CLAUDE.md's table if WinAppDriver wins.
- Make `nightly.yml`'s E2E job run this one test instead of the placeholder.
- Optional: the same check with `appium-mac2-driver` on `macos-latest`.

**Acceptance:** a green nightly E2E run that clicks a control by AutomationId, and the ADR.

**Brief:** Do F23 "NovaWindows E2E spike" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md "UI testing" first. On a GitHub Actions Windows runner, start the published QMM under Appium 3 with `appium-novawindows-driver`, find a control by `AutomationId` and click it; fall back to WinAppDriver if that fails. Record the result in `docs/decisions/0005-windows-e2e-driver.md`, update CLAUDE.md if the driver changes, and replace the nightly E2E placeholder with this test. Depends on nothing. Standard rules: worktree on `feature/f23-e2e-spike`; `plans/123-e2e-spike.md` first, `reports/123-e2e-spike.md` at the end; CLAUDE.md definition of done; tick F23 in the index; open a PR.

### F24 — E2E flows

**Goal:** five critical flows against a real window on Windows, nightly.

**Spec / rules:** CLAUDE.md "UI testing" layer 4.

**Scope:** first-run wizard; add by ID and install into a temp game folder (Live, real SteamCMD); enable/disable; open the browser and queue a mod from the real Workshop; one more chosen in the plan (for example remove). All with a temp `--app-data` and a fake temp game folder, never a real install.

**Acceptance:** the nightly job runs all flows green on Windows.

**Brief:** Implement F24 "E2E flows" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md "UI testing" and ADR 0005 (from F23) first. Write about five nightly Appium flows on Windows (first-run wizard, add by ID and install into a temp game folder, enable/disable, queue a mod from the real Workshop browser, and one more), using a temp `--app-data` and a fake game folder. Depends on F23, F08, F13, F15, F19 (merged). Standard rules: worktree on `feature/f24-e2e-flows`; `plans/124-e2e-flows.md` first, `reports/124-e2e-flows.md` at the end; CLAUDE.md definition of done; tick F24 in the index; open a PR.

### F25 — Heroic verification on real Linux

**Goal:** replace the spec's from-memory Heroic paths with verified ones. Needs the maintainer (or anyone) with a Linux machine and Heroic.

**Scope:**
- A read-only script in `scripts/` (`collect-heroic-info.sh`) that prints, with the home folder replaced by `~`: which Heroic config locations exist (native, Flatpak), the Quasimorph entry's keys in `installed.json` and the game config, the `winePrefix` value, and whether the LocalLow folder exists under `drive_c/users/*/`. No file contents beyond those keys.
- The maintainer runs it and pastes the output; the thread fixes F04's detectors, fixtures and the spec, and marks the spec facts as verified with the date.

**Acceptance:** spec test 15 (detection part) on the real machine.

**Brief:** Do F25 "Heroic verification on real Linux" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read the spec's "Auto-detection" section and the Linux detectors from F04 first. Write a read-only `scripts/collect-heroic-info.sh` that reports Heroic's config locations, the Quasimorph entry's keys, the Wine prefix and the LocalLow folder with the home folder anonymized, ask the maintainer to run it on a Linux machine with Heroic, then fix the detectors, fixtures and spec to match. Depends on F04 (merged). Standard rules: worktree on `feature/f25-heroic-verification`; `plans/125-heroic-verification.md` first, `reports/125-heroic-verification.md` at the end; CLAUDE.md definition of done; tick F25 in the index; open a PR.

### F26 — CI speed-ups

**Goal:** shorter PR feedback once the repository is public. The Linux job takes about 6 minutes, 3.5 of them Docker overhead (disk cleanup and image build).

**Scope:** measure first, then pick: a native Linux runner for PRs with the Docker job moved to nightly, or a prebuilt test image on GHCR rebuilt only when the Dockerfile changes. Keep "all three OSes pass before merge". Record the choice as an ADR.

**Acceptance:** PR CI time measured before and after in the report; no test layer lost.

**Brief:** Do F26 "CI speed-ups" from `claude-working-directory/plans/001-features.md` in the QMM repository, now that it is public. Read CLAUDE.md "Cross-platform testing" and `.github/workflows/ci.yml` first. Measure the current PR run, then either run Linux tests natively on PRs with the Docker job moved to nightly, or prebuild the test image on GHCR, keeping all three OSes required before merge; record the choice in an ADR and the before/after timings in the report. Depends on the repository being public. Standard rules: worktree on `feature/f26-ci-speedups`; `plans/126-ci-speedups.md` first, `reports/126-ci-speedups.md` at the end; CLAUDE.md definition of done; tick F26 in the index; open a PR.

### F27 — Windows acceptance run

**Goal:** prove the spec's acceptance tests 1–14 and 16–28 on a real Windows GOG install. Needs the maintainer.

**Scope:**
- A checklist report (`reports/127-acceptance.md`) with each test, how to run it, and a result column; where useful, read-only helper scripts in `scripts/` (for example, print `modprefs.json` `Order`/`Disabled`, or set a mod's `timeUpdated` in `state.json` for tests 7 and 16) that work on any machine.
- The maintainer runs the checks; the thread fixes small failures in place and opens separate threads for larger ones.
- Record the observed game behaviour for a mod missing from `Order` in the spec.

**Acceptance:** all 27 Windows checks pass or have a linked follow-up.

**Brief:** Do F27 "Windows acceptance run" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read the spec's "Acceptance tests" section first. Write `reports/127-acceptance.md` as a runnable checklist for tests 1–14 and 16–28 with machine-agnostic helper scripts where they save effort, have the maintainer run it on their Windows GOG install, fix small failures, open follow-ups for larger ones, and record the still-unknown game behaviours in the spec. Depends on all features (merged). Standard rules: worktree on `feature/f27-acceptance`; CLAUDE.md definition of done; tick F27 in the index; open a PR.

### F28 — Velopack packaging spike and release integration

**Goal:** prove Velopack on all three OSes in CI, then make its packages part of every release (ADR 0007).

**Spec:** Release pipeline; QMM self-update; ADR 0007.

**Scope:**
- Spike first (report before integrating): `vpk pack` for win-x64, linux-x64, osx-arm64 and osx-x64 in a dry-run workflow; install, then update from a second test version served from a GitHub Release feed on a branch-only draft or a fork, or a local feed if publishing isn't allowed. Answer: does `vpk` ad-hoc sign without a Developer ID, and do install and update work on Apple Silicon with an ad-hoc signature; does the AppImage run without `libfuse2`; how pre-releases map (channels vs the GitHub source switch); asset names and channels per RID.
- Ask the maintainer with the spike results before integrating: macOS Velopack or macOS manual.
- Integration: add the Velopack outputs to `release.yml` next to the plain archives, include them in `SHA256SUMS.txt` and `scripts/verify-release-assets.sh`, update the spec's asset lists.

**Out of scope:** the in-app update code (F22).

**Acceptance:** a dry run produces installable Velopack packages for every RID that passed the spike, and the asset check covers them.

**Tests:** the workflow dry run; the asset script test extended for the new names.

**Brief:** Implement F28 "Velopack packaging spike and release integration" from `claude-working-directory/plans/001-features.md` in the QMM repository. Read CLAUDE.md, ADR 0007 and the spec's "Release pipeline" and "QMM self-update" first. Run the spike, report the answers, ask the maintainer whether macOS uses Velopack, then add the Velopack packages to the release workflow and asset checks. Don't push a real tag or create a real release without asking. Standard rules: worktree on `feature/f28-velopack`; `plans/128-velopack.md` first, `reports/128-velopack.md` at the end; CLAUDE.md definition of done; tick F28 in the index; open a PR.
