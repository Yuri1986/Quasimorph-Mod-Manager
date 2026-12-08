# QMM — Product spec

Nov 29, 2026 · @Jerzy

QMM is a cross-platform desktop app that downloads Quasimorph mods (Steam Workshop through SteamCMD, GitHub releases, local archives), installs them into a non-Steam (GOG) copy of the game, manages load order and enabled state, and keeps mods and itself up to date. This doc is `docs/spec.md`. Build the whole app in one go from it. The engineering rules (code style, cleanup, SOLID, tests, folder structure) are in the companion doc, *QMM — Engineering rules* (`CLAUDE.md`).

## Stack

- **C# / .NET 10 (LTS), Avalonia UI 12.x**, MVVM with `CommunityToolkit.Mvvm`.
- **Targets:** Windows (`win-x64`) and Linux (`linux-x64`), each published as a single self-contained file. **macOS is not a target** (Jerzy, 2026-11-29; ADR 0009): Quasimorph has no native macOS build, and the Mac wrapper bundles Steam, while QMM is for non-Steam copies. On any other OS the app stops at startup with `PlatformNotSupportedException`.
- **Web view** for the Workshop browser: `Avalonia.Controls.WebView` (`NativeWebView`), which uses WebView2 on Windows and WPE WebKit or WebKitGTK on Linux.
  - **Use version 12.x.** Avalonia made the WebView open source in Avalonia 12. The 11.x packages require a paid Avalonia Accelerate license, so never reference an 11.x version.
  - Put the web view behind an `IWorkshopWebView` interface anyway, so a Linux-specific problem can be fixed by swapping the implementation (the community MIT package `NativeWebView` is the known alternative).
- `System.Text.Json` and `HttpClient`. No other dependencies without a reason.
- **Logging:** `Microsoft.Extensions.Logging` with Serilog's file sink (`Serilog.Extensions.Logging`, `Serilog.Sinks.File`, Apache-2.0), because it already does size limits, rolling and retention. See Logging.
- **All platform-specific code** (paths, trash, process detection, SteamCMD flavour, opening a file manager) lives behind interfaces in `QMM.Platform`, with one implementation per OS. The rest of the code never checks `OperatingSystem.IsWindows()` itself.

## Verified facts

Checked on a Windows GOG install on 2026-11-29: anonymous SteamCMD downloads work for Quasimorph, and the game identifies mods by the `UniqueModName` in each manifest.

| Fact | Value |
| --- | --- |
| Steam app ID | `2059170` |
| GOG product ID | `1429058266` (from `goggame-1429058266.info` in the install folder) |
| Game folder (GOG, Windows) | `<game folder>` (contains `Quasimorph.exe`, `Quasimorph_Data\`, `mods\`) |
| Where mods load from | `<game>\mods` only |
| SteamCMD output | `<steamcmd>/steamapps/workshop/content/2059170/<id>/` |

- **Anonymous SteamCMD Workshop downloads work. No Steam login is needed.** `steamcmd +login anonymous +workshop_download_item 2059170 3348894966 +quit` returns `Success`.
- **Mod layout:** each mod is one folder directly under `mods/`, with `modmanifest.json` at its root. The Workshop download already has this layout, so copy the folder contents as is.
- **SteamCMD's download folder is named by Workshop ID only** (`.../content/2059170/<id>/`). It carries no title.
- **The game accepts any mod folder name.** Folders named `MCM`, `ShowHunger` and `3781456854 Upgradeable Backpacks` all load (from `Player.log`). QMM chooses the folder name in `mods/`.
- **Existing mods often come from an external source, not SteamCMD.** In the install checked, most folders use `"<workshopId> <Title>"` and the rest use plain names (`MCM`, `QM_CentralManagement`, ...). QMM adopts them as existing installs; they are not the layout QMM produces.
- The game's log calls the folder `Mods\` while it's `mods` on disk. **Find the mods folder case-insensitively** (this matters on Linux).
- Mods may contain `thumbnail.png`, subfolders, `.pdb` files, a bundled `0Harmony.dll`, and even stray `.idea/` or `src/` folders. Copy everything.

### Manifest

All fields seen so far:

```json
{ "UniqueModName": "MagnumUpgradePlanner",
  "Assemblies": ["MagnumUpgradePlanner.dll"],
  "Dependencies": ["Crynano_ModConfigMenu"],
  "SteamTags": ["Utility", "1.0"],
  "RoomPresetNamespaceSlot": "0" }
```

`Dependencies` lists other mods' **UniqueModName** values, **not** Workshop IDs. Treat unknown fields as optional and ignore them.

### Game data folder: modprefs.json and Player.log

On Windows this is `%USERPROFILE%\AppData\LocalLow\Magnum Scriptum LTD\Quasimorph\` (Unity's `persistentDataPath`).

```json
{ "Order": ["ItemIntelligence", "NBKRedSpy_RedsOptionalTweaks", "...", "Crynano_QM_ImporterAPI"],
  "Disabled": [] }
```

- Both lists contain **UniqueModName** values, not folder names or IDs.
- **`Order` is the load order.** In `Player.log`, the game's "Mods list" (`Mod <UniqueModName> loaded.`) follows `Order` exactly.
- **`Disabled` is the game's native disable list.**
- `Player.log` records load failures, for example: `Failed init mod in Mods\<folder> directory, reason: System.IO.FileNotFoundException: Could not load file or assembly 'MCM, Version=1.7.1.0' ...`
- The same folder holds save files (`slot_*.dat`). **Never touch anything there except `modprefs.json`.**
- **Still unknown:** what the game does when `mods/` contains a mod that isn't in `Order`. It probably appends it. Check this during testing, and don't rely on either behaviour: QMM writes new mods into `Order` itself.

## Settings, auto-detection and first run

Paths are auto-detected where possible. A first-run wizard asks for the rest, and any operation whose settings are missing or invalid refuses to run and shows an error dialog.

### Settings

Settings are stored in `<AppData>/settings.json` (see Platform specifics). Each setting has a validator. "Required by" lists the features that refuse to run without it.

- `settings.json` is the only settings file the user edits, through the Settings window. QMM ships **no `appsettings.json` next to the executable**: self-update replaces that folder, and it is often read-only.
- Code reads settings with `Microsoft.Extensions.Configuration` and `IOptionsMonitor<T>`, layered with later sources winning: defaults compiled into the app, then `<AppData>/settings.json`, then environment variables prefixed `QMM_` (tests and CI), then the command line.
- Settings beyond the table (for example Serilog sinks or output templates) are not configurable.
- Configuration keys are the setting names in PascalCase without spaces (`GameFolder`, `LogRetentionDays`; case-insensitive, so the camelCase keys of `settings.json` match). An environment variable overrides one as `QMM_<Key>` (`__` separates list items: `QMM_GameProcessNames__0`), and a command-line argument as `--<Key>=<value>`.
- `settings.json` holds only what the user set; everything else falls back to the default. A list in the file replaces the default list as a whole. Keys QMM doesn't know are kept on save and are never used as settings. A value of the wrong type (for example `"logRetentionDays": "abc"`) makes the file unreadable, so it is handled like any unreadable file (see QMM's own JSON files): moved aside, defaults apply, and the UI says so.
- Environment and command-line overrides apply to the current run only and are never written to `settings.json`.
- Path settings must be absolute. Each validator's reason names the setting and the path, for example "Mods folder: \<path\> doesn't exist".
- **Game folder** counts as valid with `Quasimorph_Data/` plus `Quasimorph.exe` (the GOG Windows build, also under Wine or Proton) or `Quasimorph.x86_64` (a native Linux build, if one exists). Otherwise the message names all three: "`<folder>` doesn't contain Quasimorph_Data with Quasimorph.exe or Quasimorph.x86_64".
- An empty **Mods folder** means derived from the game folder. An empty **Launch command** means "run the game executable" on Windows.
- **Launch command:** split at spaces, with double quotes grouping a part that contains spaces (backslashes are kept, so Windows paths need no escaping), and run with the game folder as the working folder, for example `xdg-open heroic://launch/gog/1429058266` or `wine Quasimorph.exe`. When it is empty: Windows runs `<game folder>/Quasimorph.exe`, and Linux runs a native `Quasimorph.x86_64` if there is one; otherwise "Launch game" asks for a launch command. QMM watches the started process for 3 seconds: an exit with an error code in that time is reported, and still running (or a launcher that hands over and exits with 0) counts as started. The game is started detached: its output isn't piped into QMM (it shares QMM's own standard streams, like any program started from a terminal), and neither cancelling nor closing QMM stops it.
- The **GitHub token** is never stored in `settings.json`; it gets protected storage (F17). A `gitHubToken` key in the file is treated as unknown.

| Setting | Auto-detect / default | Valid when | Required by |
| --- | --- | --- | --- |
| **Game folder** | yes (see below) | contains `Quasimorph.exe` (or a platform equivalent) and `Quasimorph_Data/` | everything that touches mods |
| **Mods folder** | derived: `<game>/mods`, matched case-insensitively; can be overridden | exists and is writable; offer to create it if missing | scan, install, update, remove |
| **Game data folder** | yes (see below) | contains `modprefs.json` or `Player.log` | enable/disable, load order, auto-sort, load-failure panel |
| **SteamCMD folder** | `<AppData>/steamcmd`, bootstrapped by QMM | contains a working SteamCMD (`steamcmd.exe` / `steamcmd.sh`) | add, update, download queue |
| Retries when Steam is busy | `1` | a whole number from 0 (no retry) to 5 | add, update, download queue |
| **Game process names** | `Quasimorph.exe`, `Quasimorph` | not empty | the "game running" guard |
| **Launch command** | Windows: the game executable; Linux: empty | optional | "Launch game" only |
| Mod folder naming | `"<id> <Title>"`, or `"<id>"` | — | new installs only |
| GitHub token | empty | optional | raises the GitHub rate limit |
| Check for QMM updates on startup | on | — | — |
| Check for mod updates on startup | on | — | — |
| QMM update channel | `Stable` | `Stable`, `ReleaseCandidate` or `Developer` | — |
| Workshop browser start page | the Quasimorph browse list URL | a `steamcommunity.com` (or `www.steamcommunity.com`) URL | — |
| Theme | `System` | `System`, `Dark` or `Light` | — |
| Accent colour | `Orange` | `Orange`, `Red`, `Green`, `Teal`, `Blue` or `Purple` | — |
| Log folder | `<AppData>/logs` | exists and is writable, or can be created | — |
| Log file size limit (bytes) | `10485760` (10 MB) | 1 MB to 1 GB | — |
| Log retention (days) | `14` | 1 to 365 | — |
| Log level | `Information` | `Debug`, `Information`, `Warning` or `Error` | — |

### Auto-detection

Each detector returns candidates, and the user confirms them. A candidate is a folder that exists; detectors don't validate it further (the settings validators do). Candidates come most reliable source first, without duplicates, each tagged with where it came from. A source that fails (unreadable registry, malformed Heroic file) is logged as one warning and contributes nothing: detection never shows an error, it just finds fewer candidates.

**Game folder:**

- **Windows:** registry `HKLM\SOFTWARE\WOW6432Node\GOG.com\Games\1429058266`, value `path` (GOG Galaxy and the offline installers write it). Also check `HKLM\SOFTWARE\GOG.com\Games\1429058266`, then common folders on every ready fixed drive (`<drive>:\GOG\Quasimorph`, `<drive>:\GOG Games\Quasimorph`, `<drive>:\Program Files (x86)\GOG Galaxy\Games\Quasimorph`) and `%ProgramFiles(x86)%\GOG Galaxy\Games\Quasimorph`.
- **Linux:** the Heroic launcher's GOG library (`$XDG_CONFIG_HOME/heroic/gog_store/installed.json`, default `~/.config/heroic/...`; also the Flatpak location `~/.var/app/com.heroicgameslauncher.hgl/config/heroic/...`). The file is an object with an `installed` array; find the entry with app name `1429058266` (`appName`) and read its install path (`install_path`). A bare array is accepted too, to be lenient. Also check `~/Games/Heroic/Quasimorph` and `~/GOG Games/Quasimorph`. Lutris and Bottles: manual setup only.

**Game data folder:**

- **Windows:** `%USERPROFILE%\AppData\LocalLow\Magnum Scriptum LTD\Quasimorph` (verified).
- **Linux under Wine or Proton** (the likely case for a GOG copy): `<winePrefix>/drive_c/users/<user>/AppData/LocalLow/Magnum Scriptum LTD/Quasimorph`. Get `winePrefix` from Heroic's per-game config (`<heroic config>/GamesConfig/1429058266.json`, key `winePrefix` under `1429058266` or at the root; native and Flatpak), then search `drive_c/users/*/` (Proton uses `steamuser`, and usually keeps the Wine prefix in `<winePrefix>/pfx/`, but not always, so both are searched). `wineVersion.type` is `wine` or `proton`; QMM doesn't need it.
- **Linux with a native build** (if one exists): Unity's default, `$XDG_CONFIG_HOME/unity3d/Magnum Scriptum LTD/Quasimorph` (default `~/.config/unity3d/...`).
- The Heroic file names, keys and nesting above were checked on 2026-11-29 (F25) against the code of ludusavi 0.31.0, a save-backup tool that reads real Heroic installs. They have not been checked on a real Linux machine yet: `scripts/collect-heroic-info.sh` (read-only) collects what is needed when one is available. A detection failure means "ask the user", never an error.

### First-run wizard

Shown when `settings.json` doesn't exist, or when a required setting is invalid at startup. It can be reopened from Settings. It opens at a fixed 880 × 640 (device-independent pixels, the same on Windows and Linux at any display scaling) and can't be resized; see "Dialog size" under Settings window.

1. Run every detector. Show each setting with its detected value and a status: ✓ valid / ⚠ several candidates (pick one) / ✗ not found.
2. Each setting has a folder picker and a "Detect again" button. Validate live as the user types or picks (see "When values are validated" under Settings window).
3. A SteamCMD step offers to download it now, with progress.
4. **"Finish"** saves the settings. **"Skip for now"** is allowed and saves whatever is valid. The app opens with the missing settings marked.

- The wizard is one window (880×640) with a step list on the left and five steps: **Welcome** (what QMM does and what setup asks), **Find your game** (Game folder, Mods folder, Game data folder), **Get SteamCMD** (SteamCMD folder and Download SteamCMD), **Pick a look** (Theme and Accent colour, shown in the app at once as a preview; the saved look comes back when the wizard closes without saving it) and **Ready** (each value with ✓, ⚠ for a missing SteamCMD, ✗ for a missing required folder, and a Fix button that goes back to its step; on Linux also the application-menu and desktop-shortcut switches, see Installing and uninstalling, applied by Finish and Skip for now). The footer has Skip for now, Back and Next ("Start" on Welcome, Finish on Ready). A passed step shows ✓ in the list, or ! when it was passed with a value missing.
- The wizard edits Game folder, Mods folder, Game data folder, SteamCMD folder, Theme and Accent colour. Detection fills an empty box only; a value the user already set is kept, and "Detect again" replaces it. With several candidates the first one goes in the box, the status is ⚠ and a list offers the others, until the user picks one or types a path. The Mods folder box stays empty when derived and shows the derived path as its hint; a missing mods folder whose parent exists gets a "Create folder" button.
- "Finish" is enabled once Game folder, Mods folder and Game data folder are valid. Both buttons save only valid values that differ from the effective settings; closing the window saves nothing.
- The SteamCMD step is the folder box plus **"Download SteamCMD"**, which bootstraps SteamCMD (see SteamCMD) into the folder in the box, or into the default `<AppData>/steamcmd` when the box is empty (the box then shows it). It shows the stage (downloading, checking the download, extracting, updating) with a progress bar across the whole card below the buttons and a Cancel button, then "SteamCMD is ready in \<folder\>." or the problem with its hint (for example the Linux 32-bit libraries). Success validates the box again, so a default folder becomes ✓ without being written to `settings.json`; the wizard then stops opening at startup. **"Check SteamCMD"** next to it starts the SteamCMD already in the folder to prove it runs (see SteamCMD). Closing the wizard (or the Settings window) while a download or check is running cancels it the way Cancel does, then a message says so: "SteamCMD download stopped" with "The SteamCMD download was stopped because the window was closed. Start it again from Settings." (for a check: "SteamCMD check stopped", "The SteamCMD check was stopped ..."). The message comes once the run has ended and before anything that follows the close (the wizard opened by "Run first-run wizard", the next startup step). Nothing is shown when nothing was running, or when the run finished anyway.
- It opens after the main window when `settings.json` is missing or a required setting (the banner's list) is invalid, but not with `--exit-after-startup`. Only one wizard is open at a time.
- After **Finish** the library scans the mods folder, since the startup scan was skipped while the settings were invalid; the existing mods are then listed without a Refresh (acceptance test 1). Skip doesn't scan.
- **Existing mods after Finish** (issue #136): once that scan has run, when the library holds Workshop mods with an unknown baseline (see Mod updates), QMM asks "Existing mods found": "QMM found n Workshop mods that were installed without it, so it doesn't know which version each one is. Sync them all now? ... This may take some time." with **"Yes, sync all"** and **"No, I'll choose"**. Yes syncs them all at once, like Sync all unknown (the Sync unknown operation, so the guard asks for a running game to close; progress in the status bar and the download strip); No leaves them with their per-row Sync and More → Sync all unknown. The question isn't asked when there are none, when the Sync unknown settings are invalid (no SteamCMD folder: the banner says so), or when the scan fails (logged). It is asked after every Finish, also of the wizard opened from Settings, and the startup update checks wait for it and for a sync it starts. Skip for now never asks.

### Guard: refuse to run without the settings a feature needs

- Each operation (scan, install, update, enable/disable, reorder, remove, download queue, launch, the load-failure panel) declares the settings it needs.
- **Before every run** (not just at startup, because a drive can be unplugged or a folder deleted), validate those settings. If any is missing or invalid:
  - **Don't start the operation.** Change nothing.
  - Show an **error dialog** listing each failing setting with the reason (for example "Game data folder: not set" or "Mods folder: <game folder>\\mods doesn't exist"), with **"Open settings"** and **"Close"** buttons.
- Commands whose settings are invalid stay enabled, so the user gets the explanation when they click, but they show a ⚠ marker and a tooltip.
- The main window shows a banner while any required setting is invalid: "Setup incomplete: \<list>. \[Open settings\]". The banner and the ⚠ markers are recomputed at start, on every settings change and when Settings closes; the checks touch the file system, so they run off the UI thread, and an older check that finishes after a newer one is ignored.
- Implementation: one `IOperationGuard.EnsureAsync(Operation)`, used by every command. No ad hoc checks scattered around. Commands name an operation; the requirements catalogue (`IOperationRequirementsCatalogue`) maps it to its settings and to the game-running check (Rules 5–6). An operation that needs the game closed also needs **Game process names**, and the game is only looked for once the settings are valid.
- The game-running refusal is an error dialog too: "Quasimorph is running (\<process>). Close the game and try again.", with **"Close"** only.

| Operation (menu items) | Settings | Game closed |
| --- | --- | --- |
| Scan (Refresh) | Game folder, Mods folder | no |
| Add from Workshop (Add by ID/URL with a Workshop line) | Game folder, Mods folder, SteamCMD folder | no (it only queues) |
| Add from GitHub (Add by ID/URL with only GitHub lines) | Game folder, Mods folder | no (it only queues) |
| Install (Add from archive, Add folder) | Game folder, Mods folder | yes |
| Download queue | Game folder, Mods folder, SteamCMD folder | yes |
| Check for mod updates | Game folder, Mods folder | no |
| Update (Update all) | Game folder, Mods folder, SteamCMD folder | yes |
| Sync unknown (Sync all unknown) | Game folder, Mods folder, SteamCMD folder | yes (it reinstalls) |
| Enable/disable | Game folder, Mods folder, Game data folder | yes |
| Reorder (Auto-sort load order) | Game folder, Mods folder, Game data folder | yes |
| Clean up mod list | Game folder, Mods folder, Game data folder | yes |
| Remove | Game folder, Mods folder | yes |
| Launch game | Game folder | no |
| Load-failure panel | Game folder, Mods folder, Game data folder | no |
| Open mods folder | Game folder, Mods folder | no |
| Open game data folder | Game data folder | no |

- "Open workshop browser" is not guarded: opening it changes nothing, and what it adds goes through the download queue.
- Remove doesn't need the game data folder: without it the folder is removed and `modprefs.json` is left alone (acceptance test 2 names only enable/disable, reorder, auto-sort and the load-failure panel).
- The banner and the ⚠ markers are recomputed at startup, whenever the settings change and whenever the Settings window closes (its "Create folder" makes a folder without changing a setting); the guard still re-checks before every run. An **operation-in-progress tracker** (`IOperationTracker`) records running operations so QMM's self-update can avoid overlapping them.

## Platform specifics

Each row is an interface in `QMM.Platform` with one implementation per OS.

| Concern | Windows | Linux |
| --- | --- | --- |
| App data (`<AppData>`) | `%LOCALAPPDATA%\QuasimorphModManager` | `$XDG_DATA_HOME/quasimorph-mod-manager` (default `~/.local/share/quasimorph-mod-manager`) |
| SteamCMD download | `https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip` → `steamcmd.exe` | `.../steamcmd_linux.tar.gz` → `steamcmd.sh` |
| Trash | Recycle Bin (`SHFileOperationW` with `FOF_ALLOWUNDO`, silent, no error UI; network and other drives without a Recycle Bin are refused up front, and `FOF_WANTNUKEWARNING` makes Windows ask before a permanent delete) | freedesktop Trash spec: try `gio trash`, otherwise `$XDG_DATA_HOME/Trash/files` + `info/*.trashinfo` (home trash only) |
| Game running | process `Quasimorph` (from `Quasimorph.exe`) | native process `Quasimorph`, or any `/proc/*/cmdline` containing `Quasimorph.exe` (Wine/Proton) |
| Open folder / URL | `explorer` (its exit code is ignored) | `xdg-open` |

- **Linux SteamCMD** needs 32-bit libraries. If the first run fails with a missing-library error, show the distro hint (`lib32gcc-s1` on Debian/Ubuntu, `glibc.i686 libstdc++.i686` on Fedora) instead of a raw stack trace.
- **Trash fallback:** if trashing fails, move the folder to `<AppData>/trash/<timestamp>/` (UTC, `yyyyMMddTHHmmssfffZ`, `-2`, `-3` on a clash) and tell the user where it went, with the reason the system trash failed. Across volumes the item is copied first and the original deleted only after the copy succeeded; a cancelled copy is removed again and the original stays whole. The move runs off the UI thread. Never hard-delete.
- **Game process matching:** a process name matches a "Game process names" value ignoring case and a trailing `.exe`. Command lines (Linux `/proc/*/cmdline`) are searched only for values that end in `.exe`, as a whole file name (after the start, a space, `/` or `\`, and before the end or a space), so `grep Quasimorph` isn't the game.
- **Open URL:** only absolute `http` and `https` addresses are opened. The opener isn't waited on for more than 3 seconds: an exit with an error code in that time is reported; still running counts as opened. The opener is started detached (nothing piped, never killed), so the wait ends as soon as the opener exits, even when the browser or file manager it started keeps running.
- **Folder names:** sanitize Windows-invalid characters on every OS (`<>:"/\|?*`, control characters, trailing dots and spaces), so mods folders stay portable. Keep Unicode such as the `—` in existing titles. Each invalid character becomes a space, runs of spaces collapse to one, and a Windows device name (`CON`, `NUL`, `COM1`, ...) gets a `_` appended to its stem. The 60-character title limit counts text elements, so an emoji or accented letter is never cut in half.
- Use `Path.Combine` everywhere. Never put `\` in path string literals.
- **`<AppData>` layout:** `settings.json`, `state.json`, `queue.json`, `modlists.json` (see Mod lists), `github-cache.json` (GitHub API answers with their `ETag`, each stamped when last stored or used, a use saving its stamp at most once a day; a save after a change drops answers unused for 30 days and then the least recently used beyond 200, so a dropped answer costs one unconditional request), `logs/`, `secrets/` (the GitHub token), `staging/`, `trash/`, `update/`, `webview/`, `steamcmd/`, and optionally `workshop.js` (see "In-page badges"). `--app-data <folder>` moves all of them (a relative folder is resolved against the current folder). On Linux, an empty or relative `XDG_DATA_HOME` (like every `XDG_*` folder variable QMM reads) is ignored and the default under the home folder is used, as the XDG Base Directory spec requires. QMM creates each folder when it first needs it.

### QMM's own JSON files

`settings.json`, `state.json`, `queue.json` and `modlists.json` share one format and one store.

- A JSON object whose first property is `schemaVersion` (currently `1`), followed by the content in camelCase.
- **Atomic save:** write a temporary file next to the target, flush it to disk, then replace the target. A crash during a save leaves the previous file intact, and the temporary file is removed when the save fails.
- **Older `schemaVersion`:** migrated in memory on load, one step per version; the file is rewritten in the new format on the next save.
- **Newer `schemaVersion`** (written by a newer QMM): refused with "Update QMM to use it". The file is neither changed nor overwritten by a later save.
- **Unreadable file** (invalid JSON, not an object, missing or invalid `schemaVersion`, wrong content): renamed to `<name>.corrupt-<yyyyMMddTHHmmssZ>` (UTC; `_1`, `_2` appended on a clash) and reported with that path, so it is never overwritten silently. A save that finds such a file moves it aside the same way and logs a warning with that path. The caller then decides what to show (for example, settings fall back to defaults and say so).

## Library view (main window)

One window, laid out like RimSort: the **top bar**, the **details panel** on the left, the **Inactive** list, a column of
» « ↑ ↓ buttons, the **Active** list (the load order), the download strip while anything is queued (see Download queue),
the log drawer (see Log pane) and the **status bar**. Every folder in the mods folder is in exactly one of the two lists.

- **Resizable panes:** a splitter between the details panel and the lists, and the empty space of the » « ↑ ↓ column between the two lists, can be dragged to resize them. The panes keep their proportions when the window is resized or maximized (star widths, never fixed pixels); the details panel is at least 260 pixels wide and each list at least 220. After a drag the proportions are saved as `paneLayout` (`detailsShare`, the details panel's share of the details panel plus the lists; `inactiveShare`, the Inactive list's share of both lists) in `settings.json` and applied at the next start. It isn't a setting (not in the Settings window). A missing, unreadable or out-of-range value (outside 0.05 to 0.95) uses the defaults: 0.27 and 0.46. Behaves the same on Windows and Linux.
- Scan the mods folder on startup and on refresh, reading each folder's `modmanifest.json`. A folder that can't be read is listed with an invalid manifest and no thumbnail, and one deleted during the scan is left out; neither fails the scan. A row shows the source icon (Workshop / GitHub / local), the title, a **New** badge for a mod installed during this run until it is first selected, an **Update** badge, and a ⚠ with the warnings as tooltip. Active rows also show a drag handle and the load position.
- **Inactive** lists the installed mods that aren't active (in `Disabled`), then folders without a manifest (they can never be active). **Active** lists the active mods in load order: mods in `Order` first, then installed mods missing from `Order` (the game loads those too). Each header says how many ("3 installed, not loaded", "12 loaded, in load order").
- **Details panel:** the selected mod's preview image (its `thumbnail.png`, read only for the selected mod and off the UI thread, shown whole in a framed box of fixed height, centred, with its proportions kept and never enlarged, so resizing the panel or the window neither crops nor distorts it; "No preview image" when it has none or the file can't be read), title, UniqueModName, an update banner (Update), its warnings (with **Keep this copy** for a duplicate), Source, State ("Active, position 3", "Inactive", or why the game can't load it), Version (the status), Folder and Needs (dependencies). Buttons: **Open folder**, **Source page**, **Back up...** (see Mod backups) and **Remove**. Source page opens a GitHub repository in the default browser directly; for a Workshop mod it is a menu with **Open in browser** and **Open in Steam** (`steam://url/CommunityFilePage/<id>`); manual and archive mods have none.
- **Search:** each list has a search box that filters on every keystroke by title, UniqueModName and source (which holds the Workshop ID), ignoring case. While filtering it shows "n of m", drag and drop is off, and a row the search hides is deselected. Esc or × clears it.
- **Warnings footer** under the Active list: "n warnings" (or "No warnings") and **Check Player.log**.
- **Workshop ID detection**, in this order: (1) QMM state, (2) folder name matching `^(\d{6,12})( |$)`, which covers both `"<id> <Title>"` and a plain `"<id>"` (ASCII digits only). Mods with no ID are shown as "Manual". They aren't updatable, but are still checked for dependencies and duplicates.
- **Status:** Up to date / Update available / Unknown baseline / Removed from Workshop / Banned on Workshop / Release missing (GitHub) / Pinned (GitHub) / Not updatable (archive, manual) / Disabled.
- **Warnings** (on the row's ⚠, in the details panel and counted in the footer):
  - a missing dependency (a UniqueModName that no enabled mod provides)
  - a **duplicate UniqueModName** across folders, for example a manual `MCM` plus a Workshop copy of Mod Configuration Menu (ID `3469678797`, UniqueModName `Crynano_ModConfigMenu`); offer to keep one
  - a mod that loads before one of its dependencies
  - a folder with no manifest, or an invalid one
  - load failures from `Player.log`
- **Refresh** (status bar) runs the Scan operation through the guard. The **startup scan** runs once the main window opens and is skipped silently when Scan's settings are invalid, because the setup banner already says why. A scan asked for while another scan or Clean up mod list runs (for example after an update, sync or removal finished) isn't dropped: one more scan runs once the current one ends, shared by every request that came in meanwhile.
- Active state and load position come from `modprefs.json`. When it can't be read (game data folder not set, or the file is invalid) every mod is listed as inactive, the scan still lists every folder, an invalid file is logged as a warning, and the first edit scans again instead of guessing.
- **Selecting several mods:** Ctrl+click and Shift+click select several rows of one list; selecting in one list clears the other, and the details panel shows the last selected mod. With more than one selected, a selection bar under that list says how many and offers **Activate** or **Deactivate**, **Sync (n)**, which syncs the selected mods with an unknown baseline together (see Mod updates; other selected mods are left alone), and **Remove (n)...**, which removes every selected mod (see Remove). Delete does the same as Remove (n).
- **Keep this copy:** the details panel of a duplicate removes the other copies through Remove, all at once (one guard check and one confirmation that lists them), then scans again.

### Top bar

The logo, **Mod list ▾** with the current list's name (see Mod lists), then **Add mod ▾** (Browse the Steam Workshop, Workshop or GitHub link or ID..., From archive..., From folder...), **Workshop** (opens the Workshop browser), **Updates** (Check for mod updates, with a badge counting mods with an update), **Settings** (⚙) and **More ▾** for the commands that have no button of their own: Update all, Sync all unknown, Clean up mod list, Back up all mods... (see Mod backups), Open mods folder, Open game data folder, Open log folder, Check for QMM updates, About QMM, Remove QMM from this computer… (see Installing and uninstalling), Exit. An Add mod item whose settings are invalid shows ⚠ and names them in its tooltip (see Guard).

### Status bar

**Log** (opens the log drawer), **Downloads** (in the same style, shown only while mods download through the queue or as updates; it hides or shows the download strip, and a hidden strip shows again once the downloads end), the current mod-update step and notes, then **Refresh**, **Restore**, **Save** and **Launch game**. Save reads "Save (n)" in the accent colour while the Active list has n staged changes, and a grey "Saved" otherwise. Launch game with unsaved changes asks **Save and launch** / **Launch without saving** / **Cancel**; a save that fails or is refused launches nothing.

## Adding mods

Mods come from four sources: Steam Workshop, GitHub, a local archive, and existing folders that QMM adopts. Remote sources (Workshop and GitHub) feed one download queue, and nothing downloads until the user clicks "Download and install". A local archive installs straight away, through the same install path.

- **By ID or URL:** one text box that accepts, several at a time (newline or comma separated), Workshop IDs and URLs, and GitHub URLs (`https://github.com/<owner>/<repo>`, `.../releases`, `.../releases/tag/<tag>`). Each line is classified by its pattern and queued as the matching source. Anything else is rejected with a reason.
- **Workshop browser:** see its section.
- **Collections:** if an ID is a collection, expand it to its children (see Steam Web API). Offer "Add all" or "Add missing only".
- **From archive:** see its section. Also triggered by dropping a file on the main window.

### Mod sources and identity

Every installed mod has one **source**, recorded in state:

| Source | Recorded fields | Updatable |
| --- | --- | --- |
| `workshop` | `workshopId` | yes, through the Steam API |
| `github` | `owner`, `repo`, `assetPattern`, `tag`, `publishedAt`, `includePrerelease`, `pinned` | yes, through GitHub Releases |
| `archive` | `fileName`, `sha256`, `importedAt` ("Add folder": the folder's name, no `sha256`) | no; re-import a newer archive |
| `manual` | a folder QMM found but didn't install, with no Workshop ID in its name | no |

**`UniqueModName` is the identity across sources.** If a new install from any source has the same UniqueModName as an existing folder, the install path's duplicate check runs (replace / keep both / cancel). Replacing switches the mod's source to the new one, for example from `manual` to `github`.

### Download queue

A shared panel, visible next to the browser and in the main window.

- Each entry shows the title, the ID (or `owner/repo` with a GitHub icon) and a status badge: **Queued** / **Installed** (UniqueModName or ID already in mods) / **Update available** / **Failed** (with the error).
- Actions: remove an entry (× or the context menu), double-click to open its page in the browser, "Clear", and "Download and install".
- Adding an ID that's already queued does nothing, with a short notice.
- Successfully installed entries leave the queue. Failed ones stay.
- The queue survives closing the browser window and restarting the app (`<AppData>/queue.json`).
- **Where it sits:** a strip above the status bar (and above the log drawer), shown only while anything is queued or downloading: a header "Download queue", "n items · hides when empty" (or "working, hides when done"), the current step and the last notice, with **Clear** and **Download and install**; below it the entries as tiles in three columns (Workshop or GitHub icon, title, ID, status, the error of a failed entry, and × to remove it). Mods are added from Add mod ▾ → "Workshop or GitHub link or ID...". Double-click (or the context menu's "Open Workshop page") opens the item's page in the Workshop browser.
- **Adding:** the Add by link or ID dialog takes one link or ID per line (commas also separate) and previews, while the user types, how each line was read: "Workshop \<id>" (Workshop item or collection), "owner/repo" (GitHub repository), or the text with "Skipped: \<reason>", under a summary "n of m lines can be added, k skipped.". **Add to queue** and **Add and download all** work once one line can be added; Add and download all queues the lines and then downloads the whole queue, as Download would. The IDs are then checked with one `GetPublishedFileDetails` call: the entry keeps the title and `time_updated`, an item Steam doesn't return, that belongs to another game or that Steam banned (`banned: 1`; the reason says so, with Steam's `ban_reason` when it sends one) isn't queued, and the dialog that follows lists every line that wasn't added with its reason. If Steam can't be reached, the items are queued without a title ("Workshop item \<id>"). GitHub URLs are resolved with one release request per repository (see From GitHub), and the entry keeps the tag, the chosen file and `published_at`; a repository without a usable release is listed with its reason. The guard runs after the dialog closes, on what was typed: Add from Workshop when any line is a Workshop item or collection, otherwise Add from GitHub, which doesn't need SteamCMD. The ⚠ marker on Add mod ▾ → "Workshop or GitHub link or ID..." follows Add from Workshop.
- **Badges:** Installed when a folder in the mods folder has the entry's Workshop ID (from state or the folder name); Update available when that folder's recorded `timeUpdated` is older than the entry's; Failed when the last run failed (the error is shown under the title).
- **Running:** "Download and install" reads the details again (title, app check, and the `time_updated` recorded as the baseline), downloads every Workshop entry through SteamCMD (in runs of at most 30 items, see SteamCMD), then installs each through the install path. If the details call fails, the items are still downloaded and installed into `"<id>"` folders with an unknown baseline. Cancelling the duplicate check leaves the entry queued. A failed item keeps its error and stays; the others continue. Failures and the install path's warnings (missing dependencies, not in the load order) are shown together at the end, and the library is scanned again.
- **`queue.json`:** a corrupt file is moved aside (see QMM's own JSON files) and the queue starts empty with a status-bar note. A file written by a newer QMM, or one that can't be read (locked, no permission), is left alone and the queue isn't saved during that run, also with a status-bar note; the queue starts empty and its changes last until QMM closes. A read that is cancelled is repeated by the next change, so the file is never saved over unread. A save that fails keeps the change for the run and shows "The download queue couldn't be saved: \<reason>" in the status bar until a later save works.
- **Collections:** an ID is expanded before the items are checked, so the queue only ever holds items. All Workshop IDs of one add are sent to `GetCollectionDetails` in batches; an ID that isn't a collection, or that Steam doesn't know, stays an item (the details check gives its reason). For each collection a question shows how many items it has and how many of them are already installed (a folder with that Workshop ID, from a fresh scan), with the buttons "Add missing only" (default), "Add all" and "Cancel". Its chosen items are checked together with the other IDs in one `GetPublishedFileDetails` call, in Steam's order. "Cancel" (or closing the question) adds nothing from that collection but still queues the rest; "Add missing only" with every item installed queues nothing and says so. Nested collections are named in the question and, when the collection is added, listed among the lines that weren't added ("add it on its own"). If `GetCollectionDetails` fails, every ID is treated as an item and the notice warns that a collection added now fails at download. The questions sit between the two steps the status bar shows ("Checking the Workshop IDs for collections", then "Adding Workshop items to the download queue"), so the busy indicator doesn't run while a question waits for the user.

### Install path

Used by the queue, archives, GitHub and updates. GitHub and archive installs enter at step 2 with their staging folder as the source; their target folder name is the sanitized UniqueModName (see their section). Step 3 applies to Workshop items.

1. **Download:** batched SteamCMD calls for all Workshop items (at most 30 items per call). Each item's source is the path from its `Success. Downloaded item <id> to "<path>"` line (`<steamcmd>/steamapps/workshop/content/2059170/<id>/`), or that folder when the fallback below accepts it.
2. **Find the mod root:** the source folder if it has `modmanifest.json`. If it doesn't, but it has exactly one subfolder with `modmanifest.json`, use that subfolder (some authors wrap their upload in an extra folder). Otherwise fail the item with "no modmanifest.json". Read and validate the manifest.
3. **Choose the target folder name** under `mods/`, in this order. Here and in steps 4 and 8, folder names compare the way the OS compares paths, like `state.json`'s keys (Rules): ignoring case on Windows, exactly on Linux. A new folder's name never differs only in case from an existing folder's: such a name counts as taken.
   1. **Already tracked** in QMM state → reuse its recorded folder, even if the Workshop title has changed since. Never rename an installed mod's folder during an update.
   2. **Adopt an existing install:** an untracked folder whose name matches `^<id>( |$)`, or failing that an untracked manual folder (no Workshop ID in its name) whose manifest has the same UniqueModName → reuse that folder and start tracking it. GitHub and archive installs don't adopt by UniqueModName; such a folder goes to the duplicate check.
   3. **New install** → `"<id> <sanitized title>"`, with the title from `GetPublishedFileDetails`, truncated to 60 characters. Fall back to plain `"<id>"` if the title is empty or the API call failed. The "Mod folder naming" setting controls this step only. If a folder of that name holds the same UniqueModName, the mod is reinstalled into it (keeping user files); if it holds a different mod, `" (2)"`, `" (3)"`, ... is appended.
4. **Duplicate check:** if another folder (not the target) has the same UniqueModName, ask: replace that folder / keep both / cancel. Replace = install into the target, then send the other folders to the trash and drop their state. Keep both = install anyway and leave the conflict as a warning on both copies. Cancel = change nothing.
5. **Copy** the mod root's contents into the target with the safe swap (see Rules), keeping the user's own files. Copy into a staging folder **inside the mods folder** (`<target>.qmm-tmp`), not straight from the SteamCMD folder, so the final step is a same-volume rename. SteamCMD's folder and the mods folder are usually on different drives.
6. **Record state:** folder, title, UniqueModName, source, `timeUpdated` (from the same API response used for the check), and `installedAt`.
7. **Load order:** append the UniqueModName to `Order` in `modprefs.json` if it isn't there yet. If the game data folder isn't set, or `modprefs.json` can't be read, warn that the mod isn't in the load order, but still install it (an unreadable `modprefs.json` is never rewritten).
8. **Dependencies:** if one is missing, warn, and offer the mod's Required items (see Workshop browser) for queueing.
9. **Clean up:** delete the item from SteamCMD's workshop folder only after step 6 succeeds, so it doesn't keep a second copy of every mod.

## From archive (.zip, .tar.gz, .tgz)

An archive or an unpacked folder is extracted safely into staging, every mod inside it is found, and the selected ones go through the install path.

- Pick a file with a file dialog, or drop it on the main window. `.7z` and `.rar` are rejected with "unpack it and use 'Add folder' instead". A dropped folder is imported like "Add folder"; several dropped items are imported one after another.
- **"Add folder"** (the same flow for an already-unpacked mod folder): pick a folder and treat it like the archive's extracted contents. The original folder is copied, never moved, under the same caps as an archive; links inside it are skipped. Its mods are recorded with source `archive`, the folder's name as `fileName` and no `sha256`.
- Extract to `<AppData>/staging/<guid>/`. **Protect against zip-slip:** reject any entry whose resolved path leaves the staging folder, absolute paths (a leading `/` or `\`, a drive), names containing `:` (a Windows drive or stream), and symlinks and hardlinks. A zip's names are all checked before anything is written. Cap the total extracted size at 2 GB (counted while writing, not taken from the headers) and the entry count at 50,000, and fail clearly if they're exceeded. Archives are read with `System.IO.Compression` and `System.Formats.Tar` only.
- **Find mods inside:** every folder that contains `modmanifest.json`, at any depth, skipping nested matches inside another mod root.
  - One mod root → install it.
  - Several → show a list with checkboxes (UniqueModName and relative path) and install the selected ones. One archive can hold a mod pack.
  - None → fail with "No modmanifest.json found in \<file>".
- **Folder name:** the sanitized UniqueModName (for example `mods/NBKRedSpy_ShowHunger`). If that name is taken by a different mod, add a suffix (`-2`, `-3`, ...). A folder of that name holding the same mod is reinstalled in place, keeping user files, unless QMM tracks it with a `workshop` or `github` source: then the name counts as taken (the import goes to `-2`) and the duplicate prompt below decides, so the source never switches to `archive` without the warning. This applies to archive imports only: an install from the Workshop or GitHub over such a folder (a mod pack's mod installed again from the queue, for example) is still reinstalled in place.
- If the archive's UniqueModName belongs to a mod with a `workshop` or `github` source, the duplicate prompt warns that replacing it switches the source to `archive`, which can't be updated automatically.
- **QMM backups:** an archive or folder with QMM's backup metadata (`qmm-backup.json`, see Mod backups) restores its mod with the recorded source instead of `archive`.
- Delete the staging folder afterwards, on success or failure.

## From GitHub

A GitHub mod installs from an archive attached to a release, and updates follow new releases; repositories with only source code usually can't be installed.

- **Accepted input:** `https://github.com/<owner>/<repo>` (latest release), `.../releases` (latest release), and `.../releases/tag/<tag>` (that release, **pinned**: no updates offered unless the user unpins it).
- **Resolve:** `GET https://api.github.com/repos/<owner>/<repo>/releases/latest` (or `/releases/tags/<tag>`). Skip drafts. Pre-releases only when the per-mod option is on.
- **Pick the asset:** among the release assets, take the archives (`.zip`, `.tar.gz`, `.tgz`).
  - Exactly one → use it.
  - Several → ask once, and remember the choice as `assetPattern`: the asset name with its version numbers turned into a wildcard (`MyMod-1.4.2.zip` → `MyMod-*.zip`). Updates use the pattern automatically, and ask again only if it matches zero assets or more than one.
  - **None** → offer the repository's source archive (`zipball_url`), with a warning: most mod repositories hold source code that needs building, so this only works when the repository contains a built mod (a `modmanifest.json` next to the DLLs). If the zipball has no `modmanifest.json`, fail with exactly that explanation.
- **Download** with `HttpClient` (follow redirects to `objects.githubusercontent.com`), with progress, into `<AppData>/staging/`, then run the same steps as an archive (zip-slip protection, finding the mod roots, the multiple-roots list).
- **Folder name:** the sanitized UniqueModName, as for archives.
- **Queue entries** show a GitHub icon, `owner/repo`, the tag ("(pinned)" for a release URL), and the asset name. The asset is chosen when the repository is added, so "Download and install" only asks again when the remembered pattern no longer picks one file. "Open page" opens the release page (the releases list for an unpinned entry) in the system browser.
- **Running:** GitHub entries run after the Workshop entries, one at a time: the release again (a pinned entry's own tag), the file by the remembered pattern, the download, the archive steps, the mod picker for a mod pack, then the install path. The one-time trust notice shows before the queue starts running, so it doesn't wait in the middle of the run; "Cancel" leaves the GitHub entries queued (the Workshop entries still run, and a queue holding only GitHub entries ends without a summary or a notice). A queue holding only GitHub entries needs the Install operation's settings (no SteamCMD). A chosen source archive is remembered as the pattern `:zipball`, so updates don't ask again while the release still has no archive.
- **Update of a tracked mod:** a release that holds one mod reinstalls into the folder state records for the same `owner/repo`, even if its `UniqueModName` changed (an update of one mod uses only that mod's own folder, never another folder of the repository, such as one with the other pre-release option). On a first install the mods of a mod pack are told apart by their folder names; an update installs only the pack's mods that are installed, each into its own recorded folder, so a folder the user renamed updates in place without a duplicate prompt for its own copy (see Mod updates, Check details).
- **Download cap:** a release file larger than the archive cap (2 GB) isn't downloaded. The token is sent only to `api.github.com` (API requests and the source archive), never to the file host a download redirects to.
- **Rate limits:** anonymous GitHub API calls are limited to 60 per hour per IP, and the self-update check shares that budget.
  - Store each repository's `ETag` and send `If-None-Match`; GitHub doesn't count `304 Not Modified` responses against the limit.
  - On 403/429, show "GitHub rate limit reached, try again after \<reset time>" using `X-RateLimit-Reset`.
  - The optional **GitHub token** setting (a fine-grained token with no permissions, used only to raise the limit) is stored with OS protection: DPAPI (current user) in `<AppData>/secrets/github-token.dpapi` on Windows, a file `<AppData>/secrets/github-token` with `0600` permissions (folder `0700`) on Linux. Never log it.
- **Trust notice:** the first time the user installs from GitHub or an archive, show a one-time notice that mods run code with the game's permissions, and to install only from sources they trust. Workshop items carry the same risk; this is where users are most likely to grab a random file. "Continue" goes on and is remembered as `trustNoticeAcknowledged: true` in `settings.json` (not a setting: it isn't in the Settings window); "Cancel" stops the install, and the notice shows again next time.

## Workshop browser

An embedded browser on the Quasimorph Workshop where the toolbar "Add to queue" button always works and in-page badges are an optional layer. It reimplements RimSort's approach (studied 2026-11-29; see Reference) on Avalonia's web view. Don't port RimSort's code.

### Window and navigation

- **Window:** the web view, a toolbar (Back, Forward, Reload and Home as icon buttons, the address bar, **"Add to queue"**), and the download queue docked on the right: the same queue as the main window's strip, as a column of tiles ("n queued"; "Nothing queued. Use a tile's Add badge or the Add to queue button on a mod's page." when empty), with **Clear** and **Download and install** at the bottom.
- **Persistent profile** in `<AppData>/webview/`, so Steam cookies, age gates and language settings persist. No Steam login is needed to browse.
- **Start page and Home:** the start page setting, by default the list of every Quasimorph item, `https://steamcommunity.com/workshop/browse/?appid=2059170` (Jerzy, 2026-12-04; there is no separate "Browse all" button). An unusable setting falls back to that list. The hub (`https://steamcommunity.com/app/2059170/workshop/`) still loads and gets badges.
- **Navigation restriction:** only `steamcommunity.com` loads inside the browser. Other links open in the system browser. Load new-window requests in the same view (after the same restriction). Cancel downloads started by the browser itself: Avalonia's web view 12.1.2 has no download event, so this rests on the restriction (Steam serves no downloads from `steamcommunity.com`, and a link to any other host is cancelled and opened in the system browser). Other schemes (`steam:`, `javascript:`, `file:`, `data:`) are blocked. `www.steamcommunity.com` counts as `steamcommunity.com`; the address bar adds `https://` when it's missing.
- **Page mode**, from the URL: *detail* (`/sharedfiles/filedetails/?id=<id>` or `/workshop/filedetails/?id=`), *browse* (`/workshop/browse/` with `appid=2059170`), *hub* (`/app/2059170/workshop`), *other*. Take the ID from the `id=(\d+)` query parameter.
- Steam changes the URL with the History API. Use the web view's URL-changed event if it fires for same-document navigation; otherwise have the script report `location.href` after each `pushState`, `replaceState` or `popstate`. **Decided in F19:** Avalonia's web view has no such event, so after each completed navigation QMM runs a small watcher script (independent of `Assets/workshop.js`) that posts `{type:"url", url}` after `pushState`, `replaceState`, `popstate` and `hashchange`. Only `steamcommunity.com` URLs from these messages are taken.
- The web view exists only while the window is open; closing the window disposes it (the queue and the profile stay). Opening a queue entry while the window is closed opens the window on that item's page.

### Toolbar "Add to queue" (the primary path)

- Enabled whenever the current URL has an ID. A failed navigation to a page the browser loads clears the page's ID; a link it opens elsewhere or blocks keeps the page shown and its ID, even when the engine reports that cancelled navigation as failed. Closing the window forgets the page, the address and the notice, so the button never queues a page that isn't shown.
- Before adding, call `GetPublishedFileDetails` and confirm `consumer_app_id == 2059170`. Detect collections with `GetCollectionDetails`.
- It uses only the URL and the Web API, so it keeps working when Steam changes its HTML.

### In-page badges (a convenience layer that may break)

- **One script,** kept in an editable file `Assets/workshop.js`, so a fix after a Steam redesign needs no C# change. Inject it when each document is created if the web view supports that; **otherwise run it after each navigation completes** and from the URL-changed handler. The script must be safe to run more than once (it checks a flag before setting itself up). **Decided in F20:** Avalonia's web view has no document-created hook, so QMM runs the script after each completed navigation and after each History API address change (the `url` message); a second run in the same document only redraws. QMM reads the file on each run, so an edited script takes effect on the next page. The file ships next to the executable (`Assets/workshop.js` in the publish folder, the Linux tar.gz and the Velopack packages); a missing or empty file logs one warning per window and the browser works without badges.
- **`<AppData>/workshop.js` override (issue 21, decided by Jerzy 2026-11-30):** the script's first line is its version, `// qmm-workshop-script: N` (a whole number, raised with every change to the script; CI fails a pull request that changes the script without raising it, `scripts/check-workshop-script-version.sh`). A copy at `<AppData>/workshop.js` is used instead of the bundled file only when its version is higher than the bundled script's, so a script fixed after a Steam redesign can be used without a release (the AppImage keeps the bundled file read-only), and a stale copy never masks a fix that ships in a release. A copy without the version line, or with an equal or lower version, is ignored with a warning in the log; a bundled script without the line counts as older than any versioned copy, and a versioned copy is used when the bundled file is missing. File dates are never compared (the AppImage and archive extraction don't keep meaningful ones). Both files are read on each run, and the log names the script in use (and why a copy was ignored) once each time that changes. Open: whether Settings should show which script is in use.
- **Browse and hub pages:** find item links with `a[href*="filedetails/?id="]`, take the ID with `/id=(\d+)/`, find the tile (`.workshopItem` or `[data-publishedfileid]` on Steam's older browse page; otherwise, as on the React browse page and hub with their hashed class names, the smallest ancestor that holds every link to that item within the largest ancestor that links to no other item, so an item's image link and title link, which sit in different nested `.Panel` elements, share one badge), and add a badge: "Add" / "✓ Installed" / "– Queued". "Add" posts `add`; "– Queued" posts `remove` (QMM takes the item off the queue); "✓ Installed" does nothing. A queued item shows "– Queued" even when an older version is installed.
- **Detail pages:** a banner at the top ("Installed" / "Queued" / "Add to queue"). Its button posts `add`, or `remove` for a queued item; an installed item has no button. QMM handles `add` exactly like the toolbar "Add to queue" (guard, details call, app check, collections, then the Required items offer). Adds run one at a time, in the order they came: an Add that arrives while another is still running (its guard, details call or Required items question) waits its turn and is never dropped, and the toolbar "Add to queue" is disabled meanwhile.
- **Hide Steam's Subscribe buttons** (`.general_btn.subscribe`, `.subscribeCollection`, `.game_area_purchase_game`, `#SubscribeItemBtn`) and the "Install Steam" header button (`.header_installsteam_btn`) with an injected `<style>` rule, not by deleting them, so the hiding survives re-renders.
- **Hide Steam's cookie banner** (found in the RC1 run, 2026-12-04): on the React hub and browse pages, "Accept all" and "Reject all" do nothing in any browser, because their handler posts to `store.steampowered.com/account/ajaxsetcookiepreferences`, which the page's own `Content-Security-Policy` (`connect-src`) blocks, and it closes the banner only after that request succeeds. The script hides the banner (`dialog:has(a[href*="/account/cookiepreferences"])`, and `#cookiePrefPopup` on the older pages), each selector in a rule of its own. No choice is sent to Steam, so optional cookies stay off, as with "Reject all".
- **Re-renders:** a `MutationObserver` on `body`, debounced to 500 ms, ignoring mutations caused by its own badges (a re-entrancy flag, and after each draw the observer's pending records are taken and filtered the same way, since observer callbacks run after the flag is cleared: the draw's own mutations are skipped, while Steam's, such as tiles added during the draw, schedule the next draw).
- **JS → C#:** a JSON message `{type:"add"|"remove"|"url", id, title, url}` through the web view's message channel (`invokeCSharpAction` / `WebMessageReceived`). Validate the ID with `^\d{6,12}$`. Use the title only for display. Two more types: `{type:"required", id, url, required:[{id, title}]}` (see Required items) and `{type:"notiles", url}` (see below). Unknown types are ignored.
- **C# → JS:** after each navigation and each change to the queue or library, run `window.qmmSetState(<json>)` with `{installed:[ids], queued:[ids]}`, and the script redraws its badges. The IDs are strings (so JavaScript never rounds them), and the call does nothing when the script isn't loaded. "Installed" is the library's last scan (every download run rescans); changes are pushed once per UI turn.
- If the script finds no tiles on a browse page (selectors broken), log one warning. The toolbar button still works. The script checks 5 seconds after it starts (the hub renders late) and posts `notiles` once per page address, so a page reached through the History API is checked again, 5 seconds after QMM runs the script for it (a check scheduled for the previous address is dropped); QMM logs it as a warning.

### Required items and Linux

- **Required items (dependencies by ID):** detail pages list "Required items" that link to other Workshop items. Find that section by inspecting the live page for the selector (don't guess it). When a mod is added, offer to queue its required items that aren't installed. This fills the gap that `modmanifest.json` lists dependencies only by UniqueModName.
  - **Found by (F20):** the containers `#RequiredItems`, `.requiredItemsContainer` or `.requiredItems` holding item links; otherwise the element whose text is exactly "Required items" and the nearest ancestor, up to three levels up, that links to another item. Links to the page's own item are skipped, and each ID is kept once. Verified on the live page on 2026-11-29 (the markup check's dump of item 3842888790): `<div class="requiredItemsContainer" id="RequiredItems">` holds `<a href="https://steamcommunity.com/workshop/filedetails/?id=…"><div class="requiredItem"> title </div></a>` per item, under `<div class="rightSectionTopTitle condensed">Required items</div>` in the right sidebar. The daily markup check keeps confirming it against that page. The heading fallback works only while Steam shows English.
  - **Rate limit:** Steam answers a burst of requests with a "You've made too many requests recently" page in its new page frame, which has no detail markup; the script then finds no Required items (it posts an empty list) and the toolbar works as always. The daily check loads Steam pages one at a time, retries that page after a wait, and skips (instead of opening an issue) when Steam keeps refusing. Three scheduled skips in a row open a separate issue (issue 20), which further skips comment on and the next scheduled run without a rate limit closes; the streak is read from earlier runs' step results through the Actions API, so it needs no cache, repository variable or extra token.
  - On each detail page the script posts `required` (an empty list when there are none). QMM keeps the list per item for the window's lifetime. After the toolbar "Add to queue" or the banner's button adds that item, QMM asks "Required items: \<title> needs these Workshop items, which aren't installed or queued … Queue them too?" with "Queue them" / "Not now", listing only the items that are neither installed nor queued, and asks nothing when none are missing. "Queue them" adds them through the same workflow (details call and app check). Items whose page wasn't seen in the window (added from a browse or hub tile, or the items of a collection) are read over HTTP as below. When several added mods need items, one question lists them all ("A and B need these Workshop items ...", "A, B and 3 more mods need ..."). Only the added mods' own required items are offered, not those of the offered items in turn.
  - **Read over HTTP (issue #39):** Add by link or ID (also collections) and adds from the browser without a seen page read each newly queued item's detail page (`https://steamcommunity.com/sharedfiles/filedetails/?id=<id>`) through `IHttpClientFactory`, with a desktop browser User-Agent and `Accept-Language: en-US` (Steam sends other clients a stripped page), one page at a time with 500 ms between pages, at most 40 pages per add. The C# reader uses the same containers as `workshop.js` (`#RequiredItems`, `.requiredItemsContainer`, `.requiredItems`) and skips the item's own link. A detail page (it has `#SubscribeItemBtn` or `.workshopItemDetailsHeader`) without the section has no required items. Steam's "too many requests" page or HTTP 429 is rate limited: that item and every later one in the add stay unknown without more requests. Any other answer (network error, other HTTP status, a page without detail markup) is unknown too. Unknown is never "no requirements": the add's notice says "Couldn't check the required items of n mods; their Workshop pages list them." The key-free Web API returns no children for items, so it isn't used. Idea from SoftKnight Workshop Manager's `RequirementsService` (Apache-2.0); no code copied. The nightly Live job reads a real page.
- **Linux:** if no web view engine is installed (no WPE WebKit or WebKitGTK), the browser window explains which packages to install (WebKitGTK `libwebkit2gtk-4.1-0` on Debian/Ubuntu, `webkit2gtk4.1` on Fedora, `webkit2gtk-4.1` on Arch, or WPE WebKit) instead of the page, and the toolbar stays disabled; on Windows it names the WebView2 Runtime. The check runs each time the window opens, so an engine installed later is used without restarting QMM. Add by ID or URL keeps working.

## Startup sequence

At every start QMM checks settings, then its own updates, then mod updates, without blocking the UI.

1. **Settings check:** the first-run wizard or the setup banner.
2. **QMM self-update check.** If the user accepts, QMM updates and restarts, and the remaining steps run after the restart.
3. **Mod update check.** Skip it silently if the mods folder setting is invalid (the banner already explains why).

At startup, network failures in steps 2 and 3 are **quiet**: log them and show a small status-bar note ("Couldn't check for mod updates: Couldn't reach Steam: ..."). A check started from the menu shows failures in an error dialog. Both startup checks can be turned off in Settings (default on).

- The steps run one after another on the UI thread once the main window is open, each awaiting the previous one, so the window stays responsive. Exiting QMM cancels them before it disposes their services: nothing new starts after that. The settings are read after the wizard, so switches changed there count. `--exit-after-startup` (smoke tests) skips the whole sequence.
- Before the sequence, once the main window is open, QMM runs its other startup work in this fixed order, each part after the previous one has finished: the clean-up of interrupted installs (Rule 2, on a background thread), the library's startup scan, reading the mod lists, reading the download queue, then the sequence above. When the sequence opens the first-run wizard and it is finished, the library's scan after Finish runs before the wizard counts as closed, so the update checks start only after that scan. So the mods folder is never scanned by two of them at once. A part that fails is logged as an error and the next part still runs; startup never ends the app because of it.
- Step 2 is `IStartupSelfUpdateCheck`, implemented by QMM's self-update workflow (F22). When the user accepts a Velopack update, QMM shuts down to apply it and step 3 is left for the restarted copy. "Later", and "Update now" on a manual copy (which only opens the release page), go on to step 3.
- Right after a Velopack update restart, "Updated to \<version>" is shown between steps 1 and 2, whatever the startup switches say.
- A later successful check removes the startup note.

## Mod updates

Outdated Workshop and GitHub mods appear in one startup dialog where the user updates all, some or none, and the same check is available from the menu at any time.

- **Workshop check:** one batched `GetPublishedFileDetails` call for every mod with a known Workshop ID. A mod is outdated when the remote `time_updated` is newer than the stored baseline.
- **GitHub check:** one releases request per repository (with `ETag`) in the same pass. A mod is outdated when the newest eligible release's tag differs from the stored one **and** its `published_at` is later than the stored one (or the stored date is unknown). Pinned GitHub mods are skipped. The download queue's **Update available** badge for a GitHub entry uses the same rule.
- `archive` and `manual` mods are never checked.
- **Startup dialog:** shown only if at least one mod is outdated. Each outdated mod has a checkbox (all ticked by default), its title, source, installed date, update date, and a link to its change notes (Workshop: `https://steamcommunity.com/sharedfiles/filedetails/changelog/<id>`; GitHub: the release page). Buttons: **"Update selected"**, **"Update all"**, **"Not now"**. Nothing is remembered: the next startup checks again.
- **Unknown baseline** (installed before QMM, or by hand with a Workshop-ID folder name): **not** in the startup dialog, which would otherwise list every pre-existing mod on every start. These mods show the "Unknown baseline" status in the library, with a "Sync" button per mod and a "Sync all unknown" action that reinstalls them and records the baseline. After the first-run wizard's Finish, QMM offers to sync them all at once (see First-run wizard).
- **Manual check:** The top bar's **Updates** opens the same dialog, or says "All mods are up to date". The library also offers "Update" on each outdated mod, plus **More → Update all**.
- Updating uses the install path and needs the mods folder and SteamCMD settings, with the game not running (the usual guards).
- **Statuses:** the library shows what the last check found, kept in memory until the next one: Update available (with an "Update" button and context-menu item), Removed from Workshop (Steam no longer returns the item, or it belongs to another game), Release missing (GitHub answers 404 for the repository's latest release), Banned on Workshop (see below), and Up to date. Pinned GitHub mods show Pinned without a check. A mod whose source couldn't be asked keeps what an earlier check found; one whose source answered with nothing to show (a Workshop mod with an unknown baseline that is no longer banned) loses it, and a removed mod's status is forgotten. Disabled still wins over every other status.
- **Banned items:** the check asks Steam about every Workshop mod, also those with an unknown baseline (which are still never compared or listed). When Steam answers `banned: 1` for an installed mod, the mod shows Banned on Workshop and carries a warning on its row and in the details panel: "Steam banned this Workshop item (\<ban_reason>). A ban can mean malware: consider removing the mod." It counts in the warnings footer. Updating a banned mod fails with the ban as its reason. No extra API calls are made.
- **Check details:** a mod pack's mods share one GitHub request; mods of one repository that differ in the pre-release option are checked and updated separately, each to the release its own option finds. An update never shows a mod pack's mod picker (a first install from the queue still does): from each group's release it installs only the package's mods that match an installed mod of that group by `UniqueModName`, so a pack's other mods (another group's, or ones never installed) are left alone. Each mod is installed into its own recorded folder (also when the user renamed it, and two copies of one mod in different groups each stay in their own folder; the duplicate check then names only the other copy) and keeps its own source settings (pre-release option, asset pattern) and records the tag and date of the release its group installed; its asset pattern changes only when the update had to choose a new file for it. When a group's mods have different asset patterns (a repository that ships one file per mod), each pattern's file is downloaded once and only the mods of that pattern are matched against it, and the group still reports one result. A mod of the group that the new release no longer contains fails with "\<title>: the release no longer contains this mod.", and one whose `modmanifest.json` can't be read fails with "\<title>: its modmanifest.json can't be read, so it can't be matched to the release."; the others still install, and the group is reported as failed while the installed mods still count as updated (the library is refreshed). When a part of the group isn't updated because the user cancelled it (the file choice of one of its files, or the duplicate check of one of its mods) while other mods install, the group counts as updated with only the mods really updated, and each cancelled part adds a warning "\<titles>: not updated (cancelled)." to the warnings shown at the end; when every part is cancelled, the group is cancelled. Two copies of one mod in the same group get the release once, into the first copy's folder (the duplicate check then asks about the other); unless that check replaced it, the other copy adds a warning "\<title>: not updated (another copy of this mod was updated).". Only a group of one mod whose release holds one mod updates as described under "From GitHub" (into that mod's own folder, even if its `UniqueModName` changed); with several mods in the group, a release that shrank to one mod is matched by `UniqueModName` like a pack. A GitHub rate limit during any update check (at startup, **Check for mod updates** or **Update all**) shows a prompt: "GitHub's rate limit is used up ... resets at \<HH:mm>" with **Wait (mm:ss)**, counting down to `X-RateLimit-Reset`, and **Stop now**. Wait (or letting the countdown run out) closes the prompt, waits for the reset in the background and goes on with the same repository; Stop now (or closing the prompt) stops the remaining GitHub requests of that check and reports the limit once. Without a reset time from GitHub the check stops as well. The prompt mentions that a GitHub token raises the limit. A failed Steam call doesn't stop the GitHub checks, and the other way round.
- **Updating:** Workshop mods are updated together: one `GetPublishedFileDetails` call (whose `time_updated` becomes the new baseline), the batched SteamCMD download, then each item into its own folder (install path step 3.1, or 3.2 for an untracked `"<id> ..."` folder). If the details call fails, no Workshop mod is reinstalled, because its baseline would be lost; each is reported as failed. GitHub mods are updated one update group (repository and pre-release option) at a time, each mod with its own remembered asset pattern (asking only when that pattern no longer picks one file); the trust notice isn't shown again. Failures and warnings are shown together at the end, and the library is scanned again.
- **In the download strip:** each mod being updated (each Workshop item, each GitHub repository) shows as a tile above the queue, under "Updating mods" with "n left · hides when done": **Update waiting**, then **Downloading update** (the one SteamCMD call for all Workshop items, or the repository's release), then **Installing** (Workshop items still open once the first item is installed). An updated mod's tile goes away at once; a failed one stays with its reason until the run ends. The strip shows while updates run even with an empty queue (the empty queue part stays hidden), and hides again when they are done. The status bar still shows the current step.
- **More → Update all** checks, then updates every outdated mod without showing the dialog (it says "All mods are up to date" when there is nothing to do). It is guarded by the Update operation.
- **Sync** (per row, or the selection bar's Sync for the selected rows, in one SteamCMD call) and **Sync all unknown** reinstall Workshop mods with an unknown baseline through the same update path, so they need SteamCMD and the game closed (the Sync unknown operation). "Sync all unknown" first asks for confirmation with the number of mods.
- Only one update command runs at a time (the startup check, the menu items and the rows' buttons); a second one started meanwhile does nothing.

## QMM self-update

QMM checks GitHub Releases for a newer version of itself and offers "Update now" or "Later". **Velopack** (MIT) is the main, supported install and update method (decided by Jerzy, 2026-11-29; `docs/decisions/0007-velopack-release-and-self-update.md`). Copies installed any other way only tell the user about the new version; the user updates them by hand.

- **Repository:** a build-time constant in one place, `UpdateRepository = "Yuri1986/Quasimorph-Mod-Manager"` (https://github.com/Yuri1986/Quasimorph-Mod-Manager).
- **Two install kinds,** decided at startup by asking Velopack whether the running copy was installed by Velopack:
  - **Velopack-installed** (Windows `Setup.exe`, which installs Velopack's portable layout (see Installing and uninstalling), or Velopack's portable zip, and the Linux AppImage; F28 proved install and update on both RIDs): Velopack checks the GitHub Release feed, downloads (delta packages where available), verifies, applies and restarts. QMM shows the prompt and progress; it doesn't download or swap files itself.
  - **Manual** (the Linux tar.gz below, or any copied executable): **notify only.** QMM checks the GitHub API, shows the prompt with the release notes, and "Update now" opens the release page in the system browser. Nothing is replaced in place.
- **Check (manual copies):** on the Stable channel `GET https://api.github.com/repos/<owner>/<repo>/releases/latest`; on the other channels `/releases?per_page=100`, taking the highest version among the non-draft releases the channel offers (see Update channels). With a `User-Agent` header, through the same release client as GitHub mods: the answer is cached with its `ETag`, and the stored GitHub token (if any) is sent, which raises the limit. Compare the release tag (`v1.2.3`, SemVer 2.0 precedence; a leading `v` and `+build` metadata are ignored) with the running assembly's informational version. Ignore drafts. A 403/429 from the rate limit, or a tag that isn't a version, is a failed check, not a crash.
- **Check (Velopack copies):** Velopack's `UpdateManager` on QMM's `ChannelGithubSource` asks the release feed; a downgrade is never offered. Velopack's own `GithubSource` reads only the ten newest releases, which a run of developer builds would fill, so the subclass lists 100 releases, keeps those the update channel offers (by tag) and hands Velopack the three highest, whose `releases.<rid>.json` it reads. The stored GitHub token is passed to the source too. Network errors and rate limits are a failed check. The package carries no release notes (`vpk pack` runs before GitHub generates them), so the prompt takes them from the GitHub release of the offered tag (`/releases/tags/v<version>`, cached like every release request); if that request fails, the prompt shows the update without notes.
- **Startup prompt** (only when a newer version exists): "QMM \<new> is available (you have \<current>)", the release notes (the release `body`, as Markdown or plain text, shown as text), and **"Update now"** / **"Later"**. "Later" just closes it; the next startup asks again. A manual copy's prompt says that "Update now" opens the release page and the copy is replaced by hand.
- **Update now (Velopack):** the prompt shows the download's progress with **Cancel**. When the download is verified, Velopack's updater is started to wait for QMM to exit, and QMM shuts down normally (logs flushed); the updater applies the package and starts the new version. A cancelled or failed download changes nothing; the message stays in the prompt, so the user can try again or choose "Later". QMM's own update runs as an operation ("Updating QMM"), so nothing else starts meanwhile.
- **Manual check:** **More → Check for QMM updates** runs the same check and prompt, or says "You're on the latest version (\<current>)".
- **Release assets** (built by CI): see Release pipeline.
- **Velopack feed:** `ChannelGithubSource` on `UpdateRepository`. The channel is the RID and is stored in the installed copy, so QMM doesn't pass one. Only the test-only `--update-feed` switch (see Command line) replaces it, for one run, with a local folder or a web feed; the release notes lookup still asks GitHub and shows the update without notes when there is no such release.
- **Update channels** (ADR 0013): the setting "QMM update channel" chooses which releases count as updates, by the tag's suffix: **Stable** offers stable releases (`1.2.3`); **Release candidates** stable releases and release candidates (`-rc.N`); **Developer builds** stable releases and developer builds (`-dev.N`), never release candidates, because SemVer orders `1.2.3-dev.9` below `1.2.3-rc.1` even when it is newer. Any other suffix is never offered. The check uses the setting widened to the running copy's own kind: a release candidate uses at least Release candidates, a developer build (or a dry-run build) Developer builds, so testers get the next build of their kind without changing the setting. Narrowing the setting doesn't downgrade: the copy stays until a newer offered release exists. Velopack's channel stays the RID. The release process is in `docs/releasing.md`.
- **No GitHub account needed:** without a stored token every check is anonymous (60 requests an hour per IP address; one per start or menu check). No offered release yet (GitHub's 404 for `/releases/latest`, for example while only pre-releases exist, or none of the channel's kinds) counts as up to date, not as a failure.
- After a Velopack update restart, show "Updated to \<version>" once, in a message. Velopack's `OnRestarted` hook (in `Main`, before anything else) reports it; no command-line switch is needed.
- Run the self-update only while no other operation is in progress (a download, install or prefs write); otherwise disable "Update now" with a tooltip naming the running operation. It turns on by itself when that operation ends.
- Only one QMM update check runs at a time (the startup check and the menu item); a second one started meanwhile does nothing. Startup failures are quiet (log plus status-bar note "Couldn't check for QMM updates: ..."), menu failures show an error dialog, and a later successful check removes the note.
- Settings, state, queue and webview profile live in `<AppData>`, so they survive an update and a switch between install kinds. Every JSON file QMM owns starts with `schemaVersion: 1`, and a future format change migrates on load.
- **Install folders:** Windows wherever the installer put QMM (see Installing and uninstalling); Linux wherever the user keeps the AppImage (an update replaces that file).

## Installing and uninstalling

Windows has a wizard of QMM's own; Linux has no installer (ADR 0014, issues #71–#74, decided by Jerzy 2026-12-06).

- **Windows installer** (`QuasimorphModManager-win-x64-Setup.exe`, Inno Setup, `scripts/installer/windows/QMM.iss`): per user, no administrator rights, so Velopack can replace the files when it updates. Pages: Welcome; the install folder, default `%LOCALAPPDATA%\Programs\Quasimorph Mod Manager` (browsing to a parent folder appends `Quasimorph Mod Manager`; an upgrade proposes the previous folder); "Create a Start menu shortcut" (checked) and "Create a desktop shortcut" (unchecked), both named "Quasimorph Mod Manager"; Ready; and "Start Quasimorph Mod Manager" (checked). It installs the contents of Velopack's portable zip (`Update.exe`, `current\`, the root stub `QMM.exe` when Velopack makes one, and the `.portable` marker) and writes the per-user uninstall entry `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\{6F0B2D4E-3C1A-4E8B-9D57-2A41C8E0B913}_is1` with the full version (for example `1.0.0-dev.3`). A running QMM is closed through the Restart Manager before files are replaced.
- **Updates** come from Velopack, as for the portable zip. The `.portable` marker makes Velopack leave the shortcuts and the uninstall entry alone, so it never brings back a shortcut the user declined. At startup QMM rewrites the entry's `DisplayVersion` when the running copy is the one the entry names (its executable runs from `<InstallLocation>\current`) and the version differs (`WindowsInstallerEntryVersionSync`, the first startup step); a failed write is a warning in the log.
- **Uninstall** (Installed apps, or the uninstaller in the install folder): refuses while QMM runs from the install folder ("Close it, then choose Retry"); removes the shortcuts, the uninstall entry and QMM's own items in the install folder by name (`current\`, `packages\`, `Update.exe`, `QMM.exe`, `.portable`, `Velopack.log`, the uninstaller), then the folder only if it is empty, so files the user put there stay. Then it asks "Also delete Quasimorph Mod Manager's data?", naming `%LOCALAPPDATA%\QuasimorphModManager` and what it holds (settings, logs, mod lists, SteamCMD, the Workshop browser profile, the trash fallback folder) and that installed mods stay in the game folder; the default is No. A silent uninstall (`/VERYSILENT`) keeps the data unless `/DELETEDATA` is given. A custom `--app-data` folder is never touched.
- **Copies from Velopack's own `Setup.exe`** (developer builds before ADR 0014, in `%LOCALAPPDATA%\QuasimorphModManager`) aren't migrated: uninstall them before installing a build with this installer.
- **Linux:** the AppImage and the tar.gz go wherever the user keeps them; nothing is installed. QMM itself offers the entries an installer would make (`IDesktopIntegration`, ADR 0014): **"Add QMM to the application menu"** (checked) and **"Add a desktop shortcut"** (unchecked) on the wizard's Ready step, and the same switches in Settings → Desktop. The menu entry is `$XDG_DATA_HOME/applications/quasimorph-mod-manager.desktop` (default `~/.local/share`) with the icon `$XDG_DATA_HOME/icons/hicolor/512x512/apps/quasimorph-mod-manager.png` (QMM.png); the desktop shortcut is the same entry in the desktop folder (`XDG_DESKTOP_DIR` from `$XDG_CONFIG_HOME/user-dirs.dirs`, else `~/Desktop`; a missing folder is an error, nothing is created), made executable and marked trusted with `gio set … metadata::trusted true` where `gio` exists (GNOME launches desktop files only then). Every entry carries `X-QMM-Managed=true`; QMM reports and deletes only entries with it, so an entry the user wrote is left alone. `Exec=` names the AppImage file (`$APPIMAGE`), not its temporary mount, or the tar.gz executable, quoted per the Desktop Entry Specification. At startup (second step, after the installer entry) QMM rewrites existing entries whose `Exec=` names another path, so they follow a moved AppImage; it never creates entries then, and a failure is a warning in the log. When the entries can't be read (no home folder, an unreadable `user-dirs.dirs`), the switches show none and Settings and the wizard still open. Applying the switches fails with "Can't change the desktop entries" and the reason; Settings and the wizard both close anyway once that error has been shown (their settings are already saved). Windows hides the switches: the installer owns the shortcuts there.
- **More → "Remove QMM from this computer…"** (`IQmmRemoval`, ADR 0014). Installed mods are never touched.
  - Windows, installed copy (the uninstall entry names the running copy's folder and its uninstaller exists): "Remove QMM from this computer?" with Uninstall / Cancel; Uninstall starts the uninstaller (`UninstallString`) and closes QMM, and the uninstaller asks about the data as above. If it can't be started: "Can't start the uninstaller" and QMM stays open.
  - Windows, portable copy: nothing to uninstall; a message names the folder to delete (the one holding `Update.exe`) and, when this run uses the default `<AppData>`, the data folder.
  - Linux: a dialog says the menu entry and desktop shortcut go and QMM closes, with "Also delete QMM's data" (the default `<AppData>` folder, shown) and "Also delete the AppImage" (`$APPIMAGE`, shown), both unchecked; for the tar.gz it names the folder to delete afterwards instead. Remove deletes the entries first (a failure stops there: "Can't remove QMM", QMM stays open), then what was ticked (off the UI thread), says "QMM has been removed" and closes. If something ticked can't be deleted, the other ticked item is still deleted and "QMM was only partly removed" names what remains for the user to delete; QMM closes then too, because its entries are gone and its data may be half deleted. A running AppImage can be deleted; its mount lasts until QMM exits.
  - A custom `--app-data` folder is never offered or deleted.

## Release pipeline

`.github/workflows/release.yml` turns a version tag into a GitHub Release (the checklist around it, including release candidates, is `docs/releasing.md`; how it fits the other CI groups is ADR 0011) with both platform builds and their checksums: the Velopack packages (the main install method, ADR 0007) and the Linux tar.gz. `.github/workflows/nightly.yml` publishes a developer build the same way each night when the app in `main` changed and passed the full suite (ADR 0013).

- **Versions** (ADR 0013): stable `X.Y.Z` and release candidates `X.Y.Z-rc.N` by hand, developer builds `X.Y.Z-dev.N` automatically; `release.yml` refuses any other version. A developer build's `X.Y.Z` is the open release candidate's (or the previous developer build's, so they never go down), else the newest stable release's with the patch number + 1, or the repository variable `QMM_NEXT_VERSION` when higher; `N` counts up per `X.Y.Z` (`scripts/ci/versions.sh`).
- **Trigger:** a manual run (Actions → Release → Run workflow on `main`, with the version), which creates the tag `v<version>` on the tested commit only after every check passed, or a pushed tag `v*.*.*`. Release candidates become pre-releases. Developer builds: the nightly run (`nightly.yml`), when `main` has changes since its newest release: the full suite on `main`'s commit; when what QMM ships changed since the newest developer build or stable release (`src/`, build settings, package versions, SDK pin, solution, installer script or `packages.yml`; `scripts/ci/app-changed.sh`; docs, tests or CI alone publish nothing, and a manual run's `force_release` publishes anyway), also the assets with the developer version and all their package tests; only if everything passed, a pre-release titled "QMM \<v> (developer build)" on that commit, then post-release verification. A red night publishes nothing.
- **Clean-up:** release candidates and developer builds stay published until the next stable release; after its post-release verification, `release.yml` deletes the releases (with their files) and tags of every release candidate and developer build below it (`scripts/ci/prune-releases.sh`). Stable releases and their tags are never deleted; the `v*` tag ruleset excludes `v*-*` so the pre-release tags can be.
- **Order:** the full suite (`full-suite.yml`: build, Live, E2E on both systems, Docker image) on the tag commit itself; the assets with the tag's version and their package tests (`packages.yml`); the release; then post-release verification (`post-release.yml`). Any failure before the release stops it.
- **Dry run:** `packages.yml` builds and tests every asset without creating a release, with the version `0.0.1-dryrun.<run number>` (Velopack refuses versions below 0.0.1), whenever the full suite runs: nightly (on `main`, on nights that publish no developer build), on demand (Actions → Full suite) and on pull requests that change packaging, the installer, release scripts, self-update, platform code, the Docker image or package versions (`scripts/ci/pr-test-scope.sh`, ADR 0015; other pull requests that change more than docs run only E2E from the full suite, and none run the Live tests; the full suite's `full-suite` job is a required check). The assets stay downloadable as workflow artifacts for 14 days.
- **Linux tar.gz** (the only plain archive) holds the executable and `Assets/workshop.js` (the editable Workshop page script). Windows ships no plain archive: `Setup.exe` and the portable zip both update themselves (Jerzy, 2026-12-06).
- **Build matrix:** `win-x64` (windows-latest) and `linux-x64` (ubuntu-latest), each `dotnet publish -c Release -r <rid> --self-contained -p:PublishSingleFile=true -p:Version=<tag without v>`. Both add `-p:IncludeNativeLibrariesForSelfExtract=true`, so Avalonia's native libraries (Skia, HarfBuzz) are inside the one file and the .NET host extracts them on first start (to `DOTNET_BUNDLE_EXTRACT_BASE_DIR`, by default under the user's temp or home folder); without it the asset would hold an executable that can't start.
- **App icon:** logo mark B in orange (see Appearance), drawn by `scripts/make-app-icon.py` from the geometry of `LogoMark.axaml`. `src/QMM.App/Assets/QMM.ico` (16 to 256 px) is embedded in `QMM.exe` (so the Start menu and desktop shortcuts show it), is `Setup.exe`'s icon (Inno Setup's `SetupIconFile`) and the portable zip's (`vpk --icon`) and is the window and taskbar icon on every OS. `src/QMM.App/Assets/QMM.png` (512 px) is the AppImage's icon (`vpk --icon` on Linux), which Velopack puts in the AppImage's desktop entry.
- **Velopack packages:** `vpk` (pinned, the same version as the `Velopack` NuGet package) packs the same publish folder on each runner: `vpk pack --packId QuasimorphModManager --packTitle QMM --channel <rid> --delta None`. On Windows, Velopack's own `Setup.exe` is discarded and Inno Setup 6 (part of the `windows-latest` image) compiles `scripts/installer/windows/QMM.iss` over the unpacked portable zip into the asset of the same name (ADR 0014). Linux needs `squashfs-tools` and `zstd`. The AppImage uses Velopack's static type-2 runtime: it never loads `libfuse2`, but it mounts itself through `fusermount3`/`fusermount` (package `fuse3`). Where FUSE isn't available (containers, some minimal installs) it stops with "Cannot mount AppImage" and runs only with `APPIMAGE_EXTRACT_AND_RUN=1` or `--appimage-extract-and-run` (checked by the package tests, 2026-12-05; the earlier note that it extracts itself was wrong). No delta packages yet: each release holds only its own full package, so an update downloads the whole package; deltas need the previous release's package downloaded before `vpk pack` and can be added later.
- **Assets** of version `<v>`:
  - Windows: `QuasimorphModManager-win-x64-Setup.exe` (QMM's Inno Setup installer over Velopack's portable layout, per user, no admin; see Installing and uninstalling) and Velopack's `QuasimorphModManager-win-x64-Portable.zip`.
  - Velopack, Linux: `QuasimorphModManager-linux-x64.AppImage`.
  - Velopack feed, for each RID: `QuasimorphModManager-<v>-<rid>-full.nupkg` and `releases.<rid>.json`, which installed copies read to find and download an update. `vpk`'s `assets.<rid>.json` and `RELEASES-<rid>` aren't released: nothing reads them.
  - Plain archive (manual installs, notify only): `QMM-<v>-linux-x64.tar.gz`.
  - `SHA256SUMS.txt` over all of the above.
- **Smoke tests** run on each runner against the published executable (Windows) or the unpacked tar.gz (Linux) and against the Velopack package (the portable zip's `current/QMM.exe` on Windows, the AppImage on Linux); `--version` must print exactly the version.
- **Package tests** (`.github/workflows/packages.yml`, plans 130 and 131) run after the build and before the release, on
  both runners, against the built assets:
  - Windows (`scripts/package-tests/windows-installer.ps1`): `Setup.exe /VERYSILENT` into a chosen folder with a space
    in its name and only the Start menu task; the install folder (`current/QMM.exe`, `Update.exe`, `.portable`), the
    Start menu shortcut and no desktop shortcut, the per-user uninstall entry with the full version and no Velopack
    entry; the installed copy prints its version, passes the smoke test and logs install kind "Velopack" (the portable
    zip too). After the self-update the entry shows the new version and still no desktop shortcut or Velopack entry.
    A silent uninstall through the entry's `UninstallString` removes QMM's files, the shortcut and the entry, and
    keeps `%LOCALAPPDATA%\QuasimorphModManager` and a file the user put in the install folder. Then an install into the
    default folder with both shortcuts, and an uninstall with `/DELETEDATA` that removes the folder and the data.
  - Linux: the AppImage starts with FUSE (mounted) and, without FUSE, with `APPIMAGE_EXTRACT_AND_RUN=1` (extracted);
    it passes the smoke test and logs "Velopack"; the tar.gz logs "manual".
  - Self-update, on dry runs and real tags: a second build (patch + 1, same suffix) is packed into a local feed; the installed copy
    (Windows install, Linux AppImage) is started with `--update-feed <feed>`, "Update now" is clicked (Appium on
    Windows, the AT-SPI driver on Linux), and QMM must restart as the new version, log and show "Updated to", and keep
    `settings.json`. Before that, "Later" is checked (test 20). The feed is local, so a real tag runs it too without a
    second release.
  - Distro matrix, on dry runs and real tags: the tar.gz and the AppImage (extracted, containers have no FUSE) start under Xvfb
    and exit cleanly in bare `ubuntu:24.04`, `debian:12`, `fedora:latest` and `archlinux:latest` containers with only
    the packages the README's "Linux requirements" lists, as a normal user. The README's list is checked this way.
  - The nightly run builds a dry-run release with these tests too, on nights that publish no developer build.
- **Post-release verification** (`.github/workflows/post-release.yml`, plan 131) runs after the release exists, from
  the files users download: names and `SHA256SUMS.txt` as published; `Setup.exe` installs (into the default folder, or
  over the previous release's folder), starts and uninstalls keeping `<AppData>`; the AppImage and the tar.gz start; the installed release finds itself up to date on the real
  GitHub, and an installed copy of the previous release of the same kind (stable, release candidate or developer
  build) logs this release as available, anonymously and without `--update-feed`. Only logs are read, so older
  releases with other controls still pass. A failure opens an issue; the release stays, and the fix ships as the next
  release. It runs after every release and developer build (before the clean-up), in a nightly run that publishes nothing
  for the release `main` already is, and by hand for any published tag.
- `SHA256SUMS.txt` (`sha256sum` format) is generated over all assets, then `scripts/verify-release-assets.sh` checks that exactly the asset names above are present and that every checksum verifies. Only then is the release created with `gh release create` and all files attached.
- The informational version embedded in the build must equal the tag, so the update comparison works.

## Command line

| Switch | Effect |
| --- | --- |
| `--version` | Print the version (SemVer) and exit with code 0, without opening a window. |
| `--app-data <folder>` | Use `<folder>` instead of the platform `<AppData>` (portable use, tests). |
| `--exit-after-startup` | Close as soon as the main window has opened; the smoke tests use it. |
| `--<Setting>=<value>` | Override a setting for this run, for example `--LogLevel=Debug` (see Settings). Never saved. |
| `--webview-debug-port <port>` | Test only: the Workshop browser's WebView2 serves the Chrome DevTools Protocol on this local port (`--remote-debugging-port`), for this run. Never saved; logged as a warning. The Windows E2E flows attach Playwright to the real page with it. Other web engines ignore it. |
| `--update-feed <folder or URL>` | Test only: a Velopack copy updates from this Velopack feed (a local folder, or an `http`/`https` URL) instead of GitHub, for this run. Never saved; logged as a warning. The package tests use it to update an installed copy without publishing a release. Manual copies ignore it. |
| `--github-api <URL>` | Test only: GitHub API and download requests go to this `http`/`https` base address instead of `https://api.github.com/`, for this run. Never saved; logged as a warning. The E2E GitHub scenarios point it at a local fake GitHub to test asset choice, zipball and pinned releases (tests 25–28) without a real repository. |

Unknown arguments are ignored.

## Application commands

The menu bar was replaced by the top bar and the status bar (see Library view): Add mod ▾, Workshop, Updates, Settings
and More ▾ at the top; Refresh, Restore, Save and Launch game at the bottom; Auto-sort above the Active list.

- Launch game, Open mods folder and Open game data folder go through the guard; a launch or open failure is shown in an error dialog. Open log folder opens the folder this run logs to (or says why there is no log file). About shows the version, the repository link (opened in the browser) and "MIT License".

## Enable, disable and load order

Active state and load order are written to the game's own `modprefs.json`, with a backup before every write. Every
edit is **staged**: the lists change at once, nothing is written until **Save**, and **Restore** drops the staged
changes.

- **Activate / deactivate:** » (or Enter, a double-click, or the row's context menu) moves the selected inactive mods to the end of the Active list and removes them from `Disabled`; « moves the selected active mods to Inactive and adds them to `Disabled`. The folder stays where it is. Folders without a manifest can't be activated.
- **Load order:** the Active list is the load order. Drop a row on another to move it there (after the target when dragged down, before it when dragged up). Keyboard and accessible alternative: ↑ / ↓ in the button column, the row's context menu **Move up / Move down**, and Alt+Up / Alt+Down. Copies of a duplicate share one `Order` entry and move together.
- Edits keep the selection and re-check the warnings. The change count on Save counts mods that switched lists plus active mods that had to move (the ones outside the longest run that kept its relative order); undoing an edit by hand brings it back to "Saved". A rescan keeps the staged changes.
- **Save** writes `Order` as the active mods in load order followed by every other entry (inactive mods and mods that aren't installed keep their entries), and `Disabled`, through the guard (operation Enable/disable). A refused or failed save keeps the changes staged and shows the error.
- **"Auto-sort"** (above the Active list): a staged, stable topological sort that puts every mod after all of its `Dependencies` and otherwise keeps the current order. Report cycles instead of guessing.
  - It works on the staged load order. The entry that comes first and has all its dependencies placed goes next, so a mod only moves when a dependency forces it. Installed mods missing from `Order` are appended before sorting; entries for mods that aren't installed keep their place; dependencies on names that aren't in the list are ignored (the warnings report them). Copies of a duplicate contribute all their dependencies.
  - **Cycles:** nothing changes, and an error dialog lists each cycle as a path (`A → B → A`, "→" reads "depends on"; a mod that lists itself is `A → A`).
  - An order that already fits is left alone, and a message says so.
- **Observed case:** `blvcknwh1te_QM_MCM_IngameMenu` comes before `Crynano_ModConfigMenu` in `Order`, and the log shows it failing to load the assembly `MCM, Version=1.7.1.0`. The cause may be the order, or an outdated manual `MCM` folder.
- **Load-failure panel:** parse `Player.log` for `Failed init mod in Mods\<folder>` lines and show them next to the affected mod, with the log's timestamp (the log comes from the last game launch).
  - The timestamp is the file's last write time, because Unity's log lines carry none. The reason is the first line after `reason:`; one entry per folder. The folder may follow a path, either slash and any case of `Mods`; it is matched to mod folders case-insensitively, on every OS, because the game (a Windows program, also under Wine or Proton on Linux) may spell the folder in another case than the folder on disk.
  - A failure shows as a ⚠ on the mod's row (tooltip: time and reason) and in its details panel.
  - Every scan reads `Player.log` when the load-failure panel's settings are valid, silently otherwise (like the startup scan). The warnings footer's **Check Player.log** button reads it again through the guard, and says when there is no log. Otherwise it opens the **Player.log check** dialog: a heading ("n mods failed to load at the last game start", or "Player.log check" with "No mod failed to load at the last game start."), when the log was written and that QMM never changes it, then one card per failed mod with its title (the folder when it is no longer installed), the log's reason, a hint (the scan's other problems with the mod, or a generic one) and **Show mod**, which closes the dialog and selects the mod alone in its list. **Open Player.log** opens the file in the default text editor (only `.log` and `.txt` files are ever opened this way). An unreadable log doesn't stop a scan (logged as a warning).
- **Writing `modprefs.json`:** keep a timestamped backup (`modprefs.json.qmm-<yyyyMMdd-HHmmss>.bak`, UTC, `_1`, `_2` appended on a clash, keep the last 10; an old backup that can't be removed is logged as a warning and doesn't stop the write), then write atomically (temp file, then replace). Keep unknown keys. A write that changes nothing is skipped (no backup).
- Remove `Order`/`Disabled` entries whose mod no longer exists only when the user clicks More → "Clean up mod list", never automatically. It refuses while the Active list has unsaved changes (it writes at once). It works on a fresh scan, a message lists the removed names, and it refuses when the scan finds no mods at all (a missing or unplugged mods folder must not empty the load order).

## Mod lists

Named mod lists keep sets of active mods to switch between, and to share.

- **Stored** in `<AppData>/modlists.json`: every list (its name and its active mods in load order, each with its UniqueModName, title, and Workshop ID or GitHub `owner/repo` when it has one) and which list is **current**. A corrupt file is moved aside (see QMM's own JSON files) and QMM starts with no lists. A file written by a newer QMM, or one that can't be read (locked, no permission), is left alone and QMM starts with no lists; lists saved, loaded or imported during that run apply until QMM closes but the file isn't written. Each of these shows a status-bar note. A Save before the lists were read reads them first (or waits for the read already running), so the file never loses its lists, and the file is never read twice at once.
- **Save** (status bar) writes `modprefs.json` and then the current list. The first Save creates the list "Default". Until then the top bar shows "Default" and the menu says that no list is saved yet.
- **Mod list ▾** shows the saved lists (current one checked, with its number of mods), then **Save current as new list…**, **Import from file…** and **Export to file…**.
- **Loading a list** stages it like any other edit: exactly its installed mods become the Active list in its order, every other installed mod becomes inactive, and the list becomes current at once. Nothing is written to the game until Save; Restore goes back to the saved load order (the loaded list stays current). It needs a known load order, like activating.
- **Missing mods:** when a loaded list names mods that aren't installed, a dialog lists them (the first 10, then "and N more"), marking those QMM can't download (installed by hand), and offers **Queue for download** / **Not now** for the Workshop and GitHub ones. Queued mods go to the download queue as if added by ID or URL; once installed they join the Active list at its end.
- **Save current as new list…** asks for a name (not empty, not taken by another list, ignoring case), stores the Active list under it, makes it current and saves to the game.
- **Export to file…** writes the Active list as the current list to a JSON file the user picks (default name: the list's name, with `<>:"/\|?*` and control characters replaced by `_`): `{ "format": "qmm-mod-list", "version": 1, "name": ..., "mods": [{ "uniqueModName", "title", "workshopId" or "gitHubRepository" }] }`.
- **Import from file…** reads such a file (never changing or moving it), refuses anything else with the reason (not JSON, another format, a version below 1 or a newer one, no name, over 1 MB), drops entries without a UniqueModName, duplicates and any `gitHubRepository` that isn't `owner/repo`, adds the list (" (2)", " (3)", ... appended to a taken name) and loads it.
- Renaming and deleting lists are not offered yet.

## Remove

- Send the folder to the platform trash (see Platform specifics) and remove its UniqueModName from `Order` and `Disabled`.
- Works for manual mods too, after confirmation.
- `modprefs.json` is left alone when the game data folder isn't set, or when another remaining folder has the same UniqueModName (the game still loads that copy).
- Remove is a command of the library view: the row's context menu **Remove...** (that row), the details panel's **Remove** and **Keep this copy**, or the selection bar's **Remove (n)...** and Delete (every selected row). Several mods are removed after one guard check and one confirmation that lists them (the first 10 by name, then "and N more", plus how many QMM can't download again); a failed folder doesn't stop the others, and the failures and notes are shown together at the end. A removal that went through scans again.

## Mod backups

A mod can be saved as a zip that QMM installs again with its source, so a bad update or a removal can be undone (issue #138).

- **Where:** the details panel's **Back up...** (the selected mods of the list the selection is in, or the shown mod, like Remove), the row's context menu **Back up...** (that row, or every selected row of its list when the row is one of several selected), and **More ▾ → Back up all mods...** (every mod of the last scan). Not guarded: it only reads the mods folder the scan already read.
- **One mod** asks where to save the file (default name below, `.zip`); **several mods** ask for a folder and save each under its default name. A taken name gets `" (2)"`, `" (3)"`, ... before `.zip`; a picked file of the same name is replaced only once the new zip is complete (atomic write). Each backup is a tracked step in the status bar; a failed mod doesn't stop the others, and the failures are listed at the end. A message says where the backups went.
- **Default name:** `"<folder> backup <yyyy-MM-dd>.zip"` with the UTC date, and characters Windows doesn't allow in a file name replaced as for folder names (so a zip made on Linux opens on Windows).
- Only mods with a valid manifest can be backed up; others are left out and named in the summary. A backup can't be saved inside the mod's own folder.
- **Contents:** `qmm-backup.json` first, then the mod's folder under its own name with every file and empty folder; links are skipped. The metadata is `{ "format": "qmm-mod-backup", "version": 1, "createdAt", "mod": { "folder", "title", "uniqueModName", "source" (as in `state.json`: `workshop`, `github`, `archive` or `manual` with its fields), "timeUpdated", "installedAt" } }`.
- **Restore** is From archive (or Add folder for an unpacked backup, which finds the metadata in its only subfolder). The metadata is matched to the found mod with its `uniqueModName` (the one in the recorded folder first), and the mod goes through the install path with:
  - a `workshop` source: the Workshop ID, title and `timeUpdated` (so the update check offers the newer version again), reusing the folder state tracks for that ID, else adopting like a Workshop download, else the recorded folder name;
  - a `github` source: the repository and release, reinstalling into the recorded folder while state tracks it there for that repository, else a new folder named after the sanitized UniqueModName;
  - an `archive` or `manual` source: imported like any archive (source `archive` with the backup's file name), because there is nothing QMM could update.
- Metadata that can't be used (not JSON, another format, a version below 1 or newer than QMM knows, no mod, missing fields, a GitHub repository that isn't a valid `owner/repo`, a mod the backup doesn't hold) is logged as a warning and the backup is imported like any archive. Behaves the same on Windows and Linux.

## Appearance

The look approved by Jerzy on 2026-12-04 (design canvas "QMM UI redesign"): a neutral base with one accent colour.

- **Theme** (setting): `System` follows the operating system's light or dark mode, `Dark` and `Light` force one. **Accent colour** (setting): Orange (default), Red, Green, Teal, Blue or Purple. A changed setting repaints the open windows at once, without a restart.
- Neutral colours. Dark: background `#0F1113`, panel `#16191C`, raised `#1E2226`, border `#2C3238`, text `#E7E9EC`, muted text `#A3ABB5`. Light: background `#EEF0F3`, panel `#FFFFFF`, raised `#F5F6F8`, border `#D5D9DF`, text `#15181C`, muted text `#525A64`.
- Warnings, errors, OK and information keep their colours whatever the accent. Dark: warning `#E8B53A`, error `#F07070`, OK `#4CC38A`, information `#4C8DF0`. Light: warning `#8A5D00`, error `#B42323`, OK `#1F7A4D`, information `#0F6CBD`. Text on a warning fill (the log's problem badge, the wizard's warning step dot) is `#14110F` on dark and white on light, whatever the accent. Every view takes its colours from these theme brushes, never from fixed values: the setup banner uses the warning colours, and the message dialog's mark uses the error or information colour.
- Accents (fill on dark / fill on light; text on dark is a lighter shade so it stays readable): Orange `#E8833A` / `#B04E16`, Red `#E5534B` / `#B3261E`, Green `#56B870` / `#1F7A3D`, Teal `#3DB8A8` / `#0E7A6D`, Blue `#4C8DF0` / `#1F5FC4`, Purple `#A27AF0` / `#6B3FC4`. The selection background is the accent at 18 % opacity on dark and 12 % on light. Fluent's own accent (check boxes, focus rings) follows the setting too.
- Fonts: Inter (shipped with Avalonia) for text; the system's monospace font (Cascadia Mono, Consolas, DejaVu Sans Mono, Liberation Mono) for paths, folder names and IDs.
- Icons: Lucide (ISC licence), drawn as 2-unit round strokes on a 24 × 24 grid in the text colour (`Icon.*` geometries in `Theme/Views/Icons.axaml`, the `LucideIcon` control).
- Logo: mark B, a hexagon Q on a dark tile. The header logo follows the accent; the window and taskbar icon (`QMM.ico`) stays orange.

## Settings window

- Every setting from the Settings table, in five sections (six on Linux) picked on the left: **Game** (Game folder, Mods folder, Game data folder, Launch command, Game process names), **Downloads** (SteamCMD folder, the SteamCMD card, Retries when Steam is busy, Mod folder naming, Workshop browser start page, GitHub token), **Updates** (the three update check boxes), **Appearance** (Accent colour as six named swatches, Theme as joined System / Dark / Light buttons), **Desktop** (Linux only: "Add QMM to the application menu" and "Add a desktop shortcut", showing the entries that exist; Save creates or deletes them and each changed switch counts as a change; see Installing and uninstalling) and **Logging** (Log folder, size limit, retention, Log level). A section with an invalid value has a red dot. Each value shows ✓, ⚠ (several folders found) or ✗ next to its name, and the reason under the box.
- No game buttons (Jerzy, 2026-12-04): each folder box has its own **Open** beside Browse, enabled while the folder is valid; Launch game and the mods / game data folder commands live in the main window.
- A modal window opened by the top bar's Settings (⚙), the banner and the guard dialog's "Open settings"; only one is open at a time. It starts from the effective settings (including `QMM_` and command-line overrides) and validates every value live against the edited values, so the mods folder follows a game folder being typed. **When values are validated** (the Settings window and the wizard): the validators look at the file system, so typing in a text box validates 250 ms after the last keystroke; the change count on Save updates at once. A value picked rather than typed (Browse, a candidate, "Detect again", Download SteamCMD), a drop-down or check box, leaving the box, and pressing Enter in it validate at once (so Enter right after fixing a value reaches an already enabled Save). Save, "Run first-run wizard", Finish, Skip for now, "Create folder", Open, and moving between wizard steps first validate what is still waiting, so none of them acts on an old result (Save then refuses a value that can't be read, Finish a missing required folder, "Create folder" does nothing when the folder is no longer offered). Closing the window drops a validation still waiting. Folder settings have Browse, "Detect again" (Game folder, Game data folder), "Create folder" where offered and Open; on/off settings are check boxes, Mod folder naming and Log level drop-downs, the rest text boxes (Game process names comma-separated). The GitHub token shows only "Set" or "Not set", with a masked box, "Set token" and "Clear token"; these act at once on the protected storage (not on Save, and Cancel doesn't undo them), because the token never passes through `settings.json`.
- **Dialog size** (issues #77, #78): Settings opens at a fixed 980 × 660 device-independent pixels, the first-run wizard at 880 × 640, independent of display scaling and the same on Windows and Linux; neither can be resized. Every dialog takes the size its view asks for (message dialogs wrap at 640). Only when the screen's working area is smaller does a dialog shrink to fit it, centred, with its footer buttons always visible and the sections scrolling.
- **Save** writes only the values the user changed, so `settings.json` keeps holding only what the user set; clearing a box removes its key so the default (or derived value) applies again. Invalid values can be saved (a drive may come back later), but text that doesn't parse (letters in a number) blocks saving and the button reads "Fix the marked value". The button reads **Save (n)** in the accent colour with n changes, and a grey "Save" without; the footer says "n changes not saved yet" or "Only values you change are written to settings.json.". **Cancel** writes nothing. "Run first-run wizard" (in the footer) saves, closes the window and opens the wizard.
- Under the SteamCMD folder, a card with **"Download SteamCMD"** and **"Check SteamCMD"** works as in the wizard, on the SteamCMD folder box, including the message when the window is closed while one runs.

## Log pane

- A drawer above the status bar, opened and closed with the status bar's **Log** button (or the drawer's ×). While the drawer is closed, the Log button shows a badge with the number of warnings and errors of this run.
- Stream SteamCMD output and app actions live, **newest first**: time, level and message, in a monospace font; warnings and errors are coloured, and an exception shows as a tooltip. The same entries go to the log file (see Logging). The drawer holds this run only ("This session · full logs in the log folder").
- **Filters:** All, Info (Information and below), Warnings, Errors.
- **Copy** puts the entries the filter shows on the clipboard as plain text, oldest first, one line per entry (`HH:mm:ss LVL message`) followed by any exception lines.
- **Export to file…** opens a save dialog that suggests `qmm-log-<yyyy-MM-dd>.txt` with the types "Text file (*.txt)" (default) and "All files (*.*)", where any extension can be typed. The file always holds the same plain text as Copy.
- **Open log folder** opens the folder this run logs to, or says why there is none (also in the More menu).

## Logging

QMM writes one log file per start into the log folder, starts a new file when the size limit is reached, and deletes files older than the retention time.

- **Folder:** the Log folder setting, default `<AppData>/logs`. Not the working folder or the executable's folder: the working folder depends on how QMM was launched, and the executable's folder is often read-only (Program Files). `--app-data` moves the default with the rest of `<AppData>`.
- **One file per start**, named by the UTC start time: `qmm-<yyyyMMdd>T<HHmmss>Z.log`. A bug report then needs exactly one file, and two QMM instances never share a file.
- **Size limit:** when the file reaches the Log file size limit, logging continues in `qmm-<start>_001.log`, `_002`, and so on.
- **Retention:** at startup, delete `qmm-*.log` files in the log folder whose last write is older than the retention time. Never delete the current run's files or any file that doesn't match the pattern.
- **Each entry:** timestamp in ISO 8601 with UTC offset (local time), level, source (logger category), message, and exception with stack trace.
- **First entries of each file:** QMM version, OS and version, RID, .NET version, and the effective settings, with the GitHub token shown only as set or not set. They are written whatever the log level, followed by a warning if the log folder fell back or `settings.json` couldn't be used.
- **Unhandled exceptions** (UI thread, background tasks, the process) are logged as `Error` or `Critical`, and the log is flushed before the process exits.
- **Never log secrets:** the GitHub token, cookies from the Workshop browser profile, or authorization headers.
- **Fallback:** if the log folder can't be created or written, log to `<AppData>/logs` and show a status-bar note. If that fails too, run without a log file; logging never stops QMM from starting.
- **Applying changes:** a new log level applies at once; a new folder or size limit applies from the next start.
- **Log pane feed:** the same entries also go to an in-memory feed that keeps the last 1000 for the log pane.
- Open log folder opens the folder in the platform file manager.

## SteamCMD

- **Never bundled.** QMM doesn't ship SteamCMD: no SteamCMD file is in the repository, the release archives, the Velopack installers or packages (the release holds only `QMM` / `QMM.exe` and `Assets/workshop.js`). QMM downloads Valve's own archive from Valve's server (`steamcdn-a.akamaihd.net`, see Platform specifics) on the user's machine when the user clicks "Download SteamCMD", so QMM never redistributes Valve's binary. Keep it that way: a change that would put SteamCMD into a build output or release needs Jerzy's approval.
- QMM has **its own** copy (default `<AppData>/steamcmd`). **Don't reuse RimSort's** instance, and don't look for a system-wide SteamCMD: QMM deletes each Workshop item from SteamCMD's download folder after installing it (Install path, step 9), which would delete another tool's downloads. A user who points the SteamCMD folder at an existing copy gets it checked with "Check SteamCMD".
- **Bootstrap:** download the platform archive (see Platform specifics), verify it, extract it, mark `steamcmd.sh` executable on Linux, and run `steamcmd +quit` once to let it update itself.
- Always use `+login anonymous`. **Never ask for or store Steam credentials.**
- Batch downloads into few calls: `+login anonymous +workshop_download_item 2059170 A +workshop_download_item 2059170 B ... +quit`.
- SteamCMD prints localized text in the system language. Match only the stable English result lines, `Success. Downloaded item <id> to "<path>"` and `ERROR! Download item <id> failed (<reason>)`. Use the `<path>` from the success line, not a constructed one. A missing result line is a failure, with one fallback: when SteamCMD printed no result line at all for an item (lost output, a crash after writing), the item counts as downloaded if `<steamcmd>/steamapps/workshop/content/2059170/<id>` holds at least one file whose newest write time is no earlier than the run's start (2 seconds tolerance for coarse file system times), so a folder left by an earlier run never counts. QMM logs a Warning when it uses the fallback. An explicit `ERROR!` line always wins.
- The result lines aren't anchored to the start of a line: SteamCMD prints `Downloading item <id> ...` without a line break before them. Result lines for IDs that weren't asked for are ignored, and a non-zero exit code doesn't override the result lines.
- **Batches:** QMM puts at most 30 items on one SteamCMD command line (about 43 characters per item; Windows limits a command line to 32,767 characters, so one run of about 750 items wouldn't start, and long sessions risk timeouts). Larger downloads run batch after batch, and the progress text says which items run ("Downloading Workshop items 31–60 of 120 with SteamCMD"). Cancelling kills the running SteamCMD and starts no later batch. A SteamCMD that can't run at all stops the remaining batches, whose items carry that problem.
- **Retry:** within each batch, items that failed or got no result line (and weren't accepted by the folder fallback) are retried once in a second call: a fresh SteamCMD fails its first Workshop download with `Failure` (its log says "No workshop depot defined") until it has fetched the app's info during that run (seen on Windows and Linux CI, 2026-11-29). A SteamCMD that can't run at all isn't retried.
- **Retry when Steam is busy:** `ERROR! Download item <id> failed (Busy).` is a temporary state on Steam's side, and the immediate second call above often gets it again (it failed the Linux E2E update flow twice in one night, 2026-12-07). So after that call, the batch's items still answered with `Busy` are downloaded again in a further call, up to "Retries when Steam is busy" times (`SteamCmdBusyRetries`, default 1, 0 turns it off; a value outside 0 to 5 counts as the nearest end), each after a pause of 15 seconds. Only `Busy` is retried this way; every other reason keeps the single retry above. Before each pause QMM logs an Information entry ("Steam was busy with Workshop item(s) \<ids\>; trying again in 15 s (attempt 1 of 1)") and the progress text says "Steam is busy; trying again in 15 s (attempt 1 of 1)", then "Downloading n Workshop item(s) again with SteamCMD (attempt 1 of 1)" while the call runs. An item that is still busy after the last retry fails with "SteamCMD: download failed (Busy)"; a call that prints nothing for an item keeps its `Busy`. So with the default, a batch runs SteamCMD at most three times and waits 15 seconds; with 5 retries at most seven times and 75 seconds. Cancelling during a pause stops at once, like cancelling a run. This applies to every Workshop download (queue, updates, sync), which all go through the same client.
- **Bootstrap details:** the archive is downloaded into the SteamCMD folder (created if missing) and deleted afterwards. The folder must be an absolute path. A download that ends with fewer (or more) bytes than its `Content-Length` fails ("SteamCMD couldn't be downloaded: the download ended after X of Y bytes").
- **Verifying the download:** before anything is extracted, the whole archive is read through: every zip entry is decompressed and its CRC-32 compared with the one the zip records (the .NET zip reader doesn't check it), every tar entry is read to its end, and `steamcmd.exe` / `steamcmd.sh` must sit at the archive's top level. A damaged or cut-short archive, or an HTML page served in its place, fails with "The SteamCMD archive is damaged: ..." and leaves an existing SteamCMD in the folder untouched. There is no hash check: Valve publishes no checksum and replaces the archive with each SteamCMD release, so a pinned hash would break on every release; the HTTPS download from Valve's server is what vouches for it. The progress shows the stage as "Checking the download...".
- **Reinstall:** "Download SteamCMD" on a folder that already holds SteamCMD runs the same bootstrap over it, replacing SteamCMD's files and keeping everything else (its `steamapps/` downloads). That is the repair for a SteamCMD that stopped working. Every archive entry must stay inside the folder, and a symbolic link only when its target does too. The files the archive marks as executable, plus `steamcmd.sh`, get the execute bits. If the first `+quit` run doesn't exit with 0, it is run once more (`steamcmd.exe` exits with 7 after updating itself, seen on Windows); only an exit code of 0 counts as installed, otherwise the user sees "SteamCMD's first update failed (exit code N). Its output is in the log."
- **Missing libraries (Linux):** a line containing "error while loading shared libraries", or the shell's "No such file or directory" for `linux32/steamcmd` (a missing 32-bit loader), in a run that exits with an error, means SteamCMD can't start. The bootstrap, the check and the download then report "SteamCMD can't start because system libraries are missing." with the distro hint from Platform specifics.
- **Check SteamCMD:** the settings validation only sees that `steamcmd.exe` / `steamcmd.sh` exists. "Check SteamCMD" (next to "Download SteamCMD") proves that it runs: it runs `steamcmd +quit` in the folder in the box (or the default folder when the box is empty), with the same second run after a non-zero exit as the bootstrap, and shows "SteamCMD in \<folder\> works." or the problem. A missing executable ("\<folder\> doesn't contain steamcmd.sh."), a SteamCMD that can't be started, or a non-zero exit after both runs ("SteamCMD exited with code N. Its output is in the log.") carry the hint `Use "Download SteamCMD" to install it again.`; missing libraries carry the distro hint instead. The check can be cancelled, which kills SteamCMD ("Check cancelled."). SteamCMD may update itself during the check, so it can take minutes.
- Every SteamCMD output line is logged as Information (`SteamCMD: <line>`), so it streams to the log pane and the log file.

## Steam Web API (no key required)

- **Details:** `POST https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/` with form data `itemcount=N&publishedfileids[0]=..&publishedfileids[1]=..`. Use `result` (1 = OK), `title`, `time_updated`, `consumer_app_id` (reject anything that isn't 2059170), `banned` and `ban_reason`.
- **Collections:** `POST https://api.steampowered.com/ISteamRemoteStorage/GetCollectionDetails/v1/` with `collectioncount=1&publishedfileids[0]=<id>`. The children are in `children[].publishedfileid`.
- **Collections:** child entries with `filetype` 2 are nested collections; they're reported separately and not expanded automatically. An ID that Steam knows but that has no children is "not a collection".
- Batch at most 100 IDs per call, after dropping duplicate IDs. Steam sends 64-bit numbers (such as `publishedfileid`) as strings; accept strings and numbers.
- **Timeout and retry:** each attempt has a 30-second timeout. Network errors, timeouts, HTTP 5xx and 429 are retried once after 1 second. Other HTTP errors and unreadable answers are not retried. If any batch still fails, the whole call fails.
- **Errors are results, not exceptions:** a failed call returns a typed error (network, timeout, HTTP status, invalid response) that the UI shows instead of crashing. Each item gets its own status: OK, unavailable (Steam's per-item `result` isn't 1, or the item is missing from the answer), wrong app, or banned (`result` is 1 but `banned` is 1, with the optional `ban_reason`; a deleted item answers `result: 9` instead). Banned items are never downloaded: adding refuses them, and the download run re-checks and fails them with the ban as the reason. Only the user's own cancellation throws.

## Rules

1. **State:** `<AppData>/state.json`, never inside the mods folder. One entry per installed mod, keyed by its folder name: `folder`, `title`, `uniqueModName`, `source` (see Mod sources and identity), `timeUpdated` (Workshop; null means unknown baseline), and `installedAt`. `source` is an object whose `kind` is `workshop`, `github`, `archive` or `manual`, with that kind's fields (for example `{ "kind": "workshop", "workshopId": 3348894966 }`). Folder keys match the way the OS compares paths: ignoring case on Windows, exactly on Linux (where `Mod` and `mod` are two folders with their own entries). A corrupt `state.json` is moved aside and detection falls back to folder names; a `state.json` written by a newer QMM is left untouched, the library scan detects sources from folder names (with a warning in the log), and installs are refused until QMM is updated; an entry without a `source` is ignored. The library scan skips leftover `.qmm-tmp`/`.qmm-old` folders.
2. **Safe swap:** copy into `<mods>/<folder>.qmm-tmp`, rename the old folder to `.qmm-old`, rename the tmp folder into place, then trash `.qmm-old`. If any step fails, roll back. Clean up leftover `.qmm-tmp`/`.qmm-old` folders on startup: delete `.qmm-tmp`, trash a `.qmm-old` whose mod folder exists, and rename a `.qmm-old` whose mod folder is missing back into place.
3. **Keep user files:** config-like files inside a mod folder that the new version doesn't contain (`.txt`, `.ini`, `.cfg`, `.config`, `.json`, `.yaml`, `.yml`, `.toml`, for example `config.txt`) are copied back after the swap, and logged. Other files the new version dropped (assemblies, data) are not, so an old DLL can't come back (Jerzy, 2026-11-29). The new version is in place by then, so if the old folder can't be read the install still succeeds, with a warning that the user's files from the previous version weren't brought back and can be copied from the trash, where the old folder goes.
4. **Never touch files outside** the mods folder, `<AppData>`, and the single file `modprefs.json`. Only read `Player.log`.
5. **Game-running guard:** if the game is running, refuse to install, update, enable/disable, reorder or remove, with an error dialog, the same as for missing settings.
6. **Settings guard:** every command goes through `IOperationGuard` (see Settings).
7. Every long operation is async, cancellable and shows progress. The UI never freezes.

## Not in scope

- Uploading to the Workshop, and Steam login.
- Building mods from source code.
- macOS (ADR 0009).
- Code signing (Authenticode). Installers and delta updates come from Velopack (see QMM self-update); nothing beyond what Velopack builds.

## Reference: RimSort

RimSort ([github.com/RimSort/RimSort](https://github.com/RimSort/RimSort), GPL-3.0, Python/Qt) is a RimWorld mod manager with a SteamCMD wrapper and a Workshop browser. **Don't copy its code:** this project is C#, and copied code would also make QMM GPL-3.0. Reading it for design ideas is fine.

Its Workshop browser design, studied on 2026-11-29:

- `app/utils/steam/steambrowser/browser.py`: an embedded browser with a persistent profile. It classifies pages by URL (browse/hub/detail), removes Subscribe buttons, puts an "Add to list" button in the toolbar for detail and collection pages, and expands collections through `GetCollectionDetails`, falling back to scraping the HTML. It offers "Add All" or "Add Missing".
- `app/utils/steam/steambrowser/js_bridge.py`: a JS-to-host bridge with `add_mod_from_js(id, title)`, `remove_mod_from_js(id)` and `on_url_changed(url)`.
- `setup_web_channel_script.js`: badges on tiles, a MutationObserver with a 500 ms debounce, and a `pushState` wrapper. The host pushes the installed and queued ID sets into the page.

## Acceptance tests

The app is done when all 28 checks below pass. Tests 1–14 and 16–28 run on Windows; test 15 needs a real Linux machine with Heroic. The E2E scenarios (plan 132) are written once and run on both systems: through Appium and NovaWindows in the Windows job of `e2e.yml` (ADR 0005), and over AT-SPI in its Linux job (ADR 0010), whenever the full suite runs (nightly, on demand, matching pull requests, before a release). They cover, up to what the files and the window show (never the game itself): detection and the wizard (tests 1 and 15, GOG's registry key on Windows; Heroic package, Flathub and Proton-style configs against a `wineboot` prefix on Linux), install by ID with the real SteamCMD (5), enable/disable and Save (8), the load order with ↑, Save, Restore and Auto-sort including a dependency cycle (8, 9), Remove into the system trash, one mod and several selected with Ctrl+click (10), the guard against a fake running game for Remove, Save, Auto-sort, Clean up mod list and archive import (11, natively and under Wine), a missing mods folder with the wizard, the setup banner, the guard dialog and Settings' Create folder (2), mod lists saved, imported through the file dialog with a missing mod offered (Mod lists), the archive import through the system's file dialog with a mod pack, zip-slip, no manifest and, on Linux, `.7z` (21–24; Windows' file dialog opens a `.7z` as a folder, so there a `.7z` only arrives by drag and drop, which stays a manual check), the Player.log check (Load-failure panel), Launch game with "Save and launch" (Launch command), Theme and Accent saved and cancelled in Settings, About and the log drawer, the toolbar Add to queue in the Workshop browser (12), the duplicate check adopting the ID folder and Keep this copy (6), a Workshop update with `config.txt` kept, Not now and the top bar's Updates (7, 16), Sync all unknown (17), a real Workshop collection with Cancel and Add all (14), a deleted SteamCMD folder with Check and Download SteamCMD (4), an offline start with only the status-bar notes and the manual check's error (18), and the GitHub install, update, asset choice, zipball and pinned release against a local fake GitHub (25–28, with the test-only `--github-api`). The package tests refuse the self-update prompt with "Later" on the installed Setup.exe copy and the AppImage, check that startup goes on to the mod update check and that More → Check for QMM updates offers the version again (20), and then update through "Update now" (19, against a local feed). The Windows E2E job also checks test 12 and the Workshop browser checks of report 119 inside QMM's real WebView2 window, with Playwright attached over the DevTools Protocol (QMM started with the test-only `--webview-debug-port 9222`): the profile in `<AppData>/webview`, badges and Add on the tiles, the address bar following History API navigation, the banner replacing Subscribe, Required items, the profile surviving a reopen, and double-clicking a queue entry; a link to another site opening the system browser stays manual. On Linux, what a real Heroic writes stays manual.

**Settings and setup**

1. **Fresh Windows run:** on a machine with a GOG install and existing mods, the wizard detects the game folder (from the GOG registry key) and the LocalLow game data folder. SteamCMD bootstraps. After Finish, QMM offers to sync the Workshop mods with an unknown baseline, and every existing mod is listed. The `"<id> <Title>"` mods show their IDs; `MCM` and the others show as Manual.
2. **Skip the wizard** with no game data folder set. Install still works and warns about the load order. Activate/deactivate, Save and the load-failure panel each show the error dialog naming "Game data folder", and change nothing.
3. Set the mods folder to a path that doesn't exist. Install, update and remove each show the error dialog and change nothing. The banner shows.
4. Delete the SteamCMD folder while QMM is running. "Download and install" shows the error dialog with "Open settings". In Settings, "Check SteamCMD" reports the missing `steamcmd.exe` with the reinstall hint, and "Download SteamCMD" followed by "Check SteamCMD" reports that it works.

**Mods**

5. Add `3348894966` (Double Backpack Size). It installs as `mods/3348894966 Double Backpack Size/`, is appended to `Order`, and **the backpack is bigger in-game**.
6. With an untracked `3469678797` folder and the manual `MCM` folder both holding `Crynano_ModConfigMenu`, add `3469678797` (Mod Configuration Menu). It installs into the existing `3469678797` folder (adopting it), and the duplicate check names `MCM`. After Keep both, the library's duplicate warning names both folders, and Keep this copy sends the other one to the trash.
7. Set `timeUpdated` in state.json to an old value → "Update available" → Update reinstalls the mod. A `config.txt` in the mod survives the update.
8. Deactivate a mod («) and Save → its UniqueModName is in `Disabled`, a backup exists, and in-game the mod is off. Nothing is written before Save. Activate it again (») and Save → it's back.
9. Auto-sort moves `Crynano_ModConfigMenu` before `blvcknwh1te_QM_MCM_IngameMenu`.
10. Remove sends the folder to the trash and removes the mod from `Order` and `Disabled`.
11. With the game running, install, update, enable/disable, reorder and remove are blocked by the error dialog.

**Browser**

12. Open the hub, and tiles show badges. Click "Add" on two mods, and they appear in the queue as "Queued". Installed mods show ✓. On a detail page the toolbar "Add to queue" works, and Steam's Subscribe button is hidden. "Download and install" installs both mods.
13. Rename `Assets/workshop.js` so it fails to load. The browser still works, and the toolbar "Add to queue" still adds mods.
14. Add a collection URL, and the "Add all / Add missing only" choice appears.

**Linux** (a real Linux machine with Heroic)

15. The wizard detects the Heroic install and the Wine-prefix game data folder, or asks cleanly when detection fails. SteamCMD bootstraps (or shows the 32-bit library hint). Install, trash and the game-running guard work with the game under Wine.

**Updates**

16. Set a mod's `timeUpdated` to an old value and restart: the startup dialog lists only that mod, ticked. "Not now" closes it. The top bar's **Updates** shows it again, and "Update selected" updates it.
17. Unknown-baseline mods don't appear in the startup dialog. "Sync all unknown" gives them baselines, and they then show "Up to date".
18. Run with no network: startup shows only the status-bar note and no dialogs. A manual check shows an error dialog.
19. **Self-update:** publish `v1.0.0` and `v1.0.1` from CI to the real repository (or two release candidates, `v1.0.0-rc.1` and `-rc.2`, as `docs/releasing.md` describes; the versions in the steps change accordingly). Install 1.0.0 with the Velopack installer, run it, and accept the prompt: it updates, restarts as 1.0.1, shows "Updated to 1.0.1", and keeps all settings. Run the Linux tar.gz 1.0.0: the prompt appears, and "Update now" opens the release page without changing any file.
20. Refuse the self-update prompt: the app continues to the mod update check, and **More → Check for QMM updates** offers it again.

**Archives and GitHub**

21. Zip one of the existing mod folders (for example `ShowHunger`), remove it from `mods/`, and drop the zip on the window. It installs as `mods/NBKRedSpy_ShowHunger` with source `archive`, and the duplicate check doesn't fire.
22. A zip holding two mod folders → the selection list appears, and both install.
23. A crafted zip with a `../evil.txt` entry is rejected, and nothing is written outside staging.
24. A zip with no `modmanifest.json` fails with the clear message, and staging is cleaned up.
25. Use `https://github.com/NBKRedSpy/QM_SortToTabs` (picked by Jerzy, 2026-11-29; it publishes one release archive). Add its URL, and it shows in the queue with a GitHub icon. "Download and install" installs it with source `github`. Edit the stored `publishedAt` and `tag` back in state.json (an update needs a later release **and** another tag, see Mod updates), and the startup dialog offers the update.
26. A repository with several archive assets asks once. The next update uses the remembered pattern without asking.
27. A repository with no release archives offers the zipball. If the zipball holds source code only, it fails with the "needs building" explanation.
28. A pinned `.../releases/tag/<tag>` install isn't offered updates.
