# 105 — Trash, process detection, shell open (F05): report

2026-11-29 · plan: `plans/105-platform-services.md`

## What was built

- **Trash.** `ITrash` (`TrashWithFallback`) tries the OS's `ISystemTrash` implementations in registration order,
  then `AppDataTrashFallback` (`<AppData>/trash/<yyyyMMddTHHmmssfffZ>/<name>`). `TrashResult` says where the item
  went and why each system trash failed; `TrashFailedException` when everything failed. Nothing is ever deleted
  except the source of a cross-volume copy, after the copy succeeded.
  - Windows: `WindowsRecycleBin` (`SHFileOperationW`, `[LibraryImport]`, approved exception in
    `docs/solid-exceptions.md`). Network and non-fixed/removable drives are refused up front because
    `SHFileOperation` would delete permanently there; `FOF_WANTNUKEWARNING` covers drives whose bin is switched off.
  - Linux: `GioTrash`, then `FreedesktopHomeTrash` (info file reserved with `CreateNew`, percent-encoded path,
    local-time `DeletionDate` as the freedesktop spec requires).
  - macOS: `FinderTrash` (`osascript`, path as argument, 30 s timeout), then `MacOSHomeTrash` (`~/.Trash`, `name 2`).
- **Game detection.** `IGameProcessDetector.FindRunningGameAsync(gameNames)` per OS, with the shared
  `GameProcessMatcher` and `IRunningProcessList`. Linux reads `/proc/<pid>/cmdline` through `IFileSystem`; macOS
  runs `ps -axww -o pid=,args=`.
- **Shell open.** `IShellLauncher` (`ShellLauncher`) with per-OS `IShellOpenCommandFactory` (`explorer`,
  `xdg-open`, `open`). http/https only; waits at most 3 s for the opener.
- Registration: `AddQmmSystemIntegration()` (Core) and `AddQmmPlatformSystemIntegration()` (Platform), all
  transient.

## Tests

- Unit: 151 pass on Linux (matcher, three detectors, trash chain, fallback, freedesktop and macOS home trash, gio,
  Finder, shell launcher, composition). The `/proc` detector tests skip on Windows because `MockFileSystem` there
  refuses the rooted POSIX path `/proc`.
- Integration: real OS trash of a temp folder (Windows Recycle Bin, macOS Finder or `~/.Trash`, Linux `gio` when
  installed, skipped otherwise, as in the Docker image), freedesktop home trash and fallback on disk, the running
  process list, and a real process with a Wine-like `.exe` command line found through `/proc` / `ps`.

## Known limits and follow-ups

- Linux uses the home trash only. A mods folder on another file system than `$XDG_DATA_HOME` goes through `gio`
  (which handles `$topdir/.Trash-$uid`) or, without `gio`, ends in the `<AppData>/trash` fallback.
- No logging yet: F03 isn't merged. `TrashResult.SystemTrashFailures` carries the reasons for the caller to log and
  show; F03 can add `ILogger<T>` to `TrashWithFallback`.
- On a developer's Linux machine with `gio`, the integration test sends a temp folder to that user's real trash.
  If `/tmp` is a separate mount that `gio` refuses, that test fails there; CI (Docker, no `gio`) skips it.
- macOS Finder may ask once for permission to control Finder; until allowed, QMM falls back to `~/.Trash`.
