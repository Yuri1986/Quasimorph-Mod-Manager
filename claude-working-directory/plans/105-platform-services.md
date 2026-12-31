# 105 — Trash, process detection, shell open (F05)

2026-11-29 · requested by the maintainer · brief: `plans/001-features.md`, F05

## Goal

The remaining per-OS services: send a folder or file to the trash (never hard-delete), detect the running game
(including Wine, Proton and CrossOver), and open a folder or a web page with the OS.

## Decisions

- **P/Invoke approved.** The maintainer confirmed on 2026-11-29 that `static partial` `[LibraryImport]` declarations are an
  allowed framework-required static, kept private and nested inside the one class that uses them
  (`WindowsRecycleBin`). Recorded in `docs/solid-exceptions.md`.
- **Windows trash: `SHFileOperationW`, not `Microsoft.VisualBasic.FileIO`.** VisualBasic can't suppress the shell's
  error dialogs, so a failure would pop up a Windows dialog before QMM falls back. Flags: `FOF_ALLOWUNDO`,
  `FOF_NOCONFIRMATION`, `FOF_NOERRORUI`, `FOF_SILENT`, `FOF_WANTNUKEWARNING`. `SHFileOperation` deletes permanently
  when a drive has no Recycle Bin, so QMM refuses network and unknown drives up front (fallback instead), and
  `FOF_WANTNUKEWARNING` makes Windows ask before a permanent delete on drives where the bin is switched off.
- **Interfaces in Core, implementations per OS in Platform** (as in F01):
  - `ITrash` (Core): what callers use. `TrashWithFallback` (Core) tries every registered `ISystemTrash` in
    registration order, then `ITrashFallback`. It returns a `TrashResult` (system trash or fallback folder, where it
    went, and why the system trash failed). If every step fails it throws `TrashFailedException`.
  - `ISystemTrash` (Core), per OS in Platform: Windows `WindowsRecycleBin`; Linux `GioTrash` (`gio trash`) then
    `FreedesktopHomeTrash` (`$XDG_DATA_HOME/Trash/files` + `info/*.trashinfo`, written first with
    `FileMode.CreateNew` to reserve the name, as the freedesktop spec asks); macOS `FinderTrash` (`osascript`, path
    passed as an argument, never spliced into the script) then `MacOSHomeTrash` (`~/.Trash`). A failure throws
    `SystemTrashException`.
  - `ITrashFallback` (Core) / `AppDataTrashFallback`: moves to `<AppData>/trash/<yyyyMMddTHHmmssfffZ>/<name>`
    (UTC from `IClock`, `-2`, `-3` on a clash). Across volumes it copies, then deletes the source only after the
    copy succeeded.
  - Only the home trash is used on Linux. A folder on another file system than `$XDG_DATA_HOME` fails the home
    trash and ends up in the fallback; `$topdir/.Trash-$uid` isn't implemented (noted in the report).
- **Game detection:** `IGameProcessDetector.FindRunningGameAsync(processNames, ct)` takes the names from the
  caller (the "Game process names" setting comes from F02, which runs in parallel), and returns the first match
  (`RunningProcessInfo` with id and name) or `null`.
  - `IGameProcessMatcher` / `GameProcessMatcher` (Core, pure logic): a process name matches a setting value
    ignoring case and a trailing `.exe`. A command line matches when it contains a setting value that ends in
    `.exe`, as a whole file name (after start, space, `/` or `\`, and before end or space). Names without `.exe`
    aren't searched in command lines, so `grep Quasimorph` doesn't count as the game.
  - `IRunningProcessList` (Core) / `SystemRunningProcessList` (Platform/Shared, `Process.GetProcesses`).
  - Windows: names only. Linux: names, then `/proc/<pid>/cmdline` read through `IFileSystem` (so tests use a
    fixture `/proc` tree in `MockFileSystem`). macOS: names, then `ps -axo pid=,args=` through `IProcessRunner`.
- **Shell open:** `IShellLauncher` (Core) / `ShellLauncher` (Core) with `OpenFolderAsync` (must exist) and
  `OpenUrlAsync` (http and https only, so a web page can't make QMM run another scheme handler). The per-OS part is
  `IShellOpenCommand` (Platform): `explorer`, `xdg-open`, `open`, run through `IProcessRunner`. `explorer` returns
  exit code 1 on success, so its exit code is ignored. `xdg-open` can block while the browser runs, so the launcher
  waits at most 3 s: an exit within that time with a non-zero code throws `ShellLaunchException`; still running
  means launched (the process is not killed).
- **No logging yet.** F03 (logging) isn't merged; `TrashResult` carries the system-trash errors so the caller can
  show and log them. F03 can add `ILogger<T>` here later.
- **Registration:** `AddQmmSystemIntegration()` in Core and `AddQmmPlatformSystemIntegration()` in Platform, in
  their own files so the parallel threads (F02, F04, F12) don't edit the same extension class. All transient: no
  shared state, nothing disposable.

## Out of scope

The guard that uses the detector (F07). Remove and the safe swap that use the trash (F10).

## Tests

- Unit: matcher, the three detectors (fake process list, `/proc` fixture with a Wine command line, scripted `ps`),
  `TrashWithFallback` order and failures, `AppDataTrashFallback` (folder, file, clash, cross-volume copy),
  `FreedesktopHomeTrash` (trashinfo content, name clash, percent-encoding), `GioTrash`, `FinderTrash`,
  `ShellLauncher` per OS command, composition (resolves the services, `ISystemTrash` order per OS).
- Integration per OS: real trash of a temp folder through the real implementations (Windows Recycle Bin, macOS
  Finder or `~/.Trash`, Linux `gio` where installed, else skipped with the reason), the freedesktop home trash and
  the fallback on the real file system in temp folders, and `SystemRunningProcessList` finding the test process.
