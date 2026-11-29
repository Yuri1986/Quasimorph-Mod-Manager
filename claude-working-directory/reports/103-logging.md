# 103 — Logging (F03): report

2026-11-29 · plan: `plans/103-logging.md`

## What was built

Everything in the plan's table: Serilog behind `ILogger<T>` with one file per start named by UTC start time, `_001`
size rollover, retention cleanup at startup, first entries with the GitHub token shown as set / not set, unhandled
exception logging with flush, the folder fallback chain with a reason for F06's status bar (`ILogSession.Target`),
live level changes, and `ILogFeed` for F06's log pane.

## Acceptance criteria

| Criterion | Evidence |
| --- | --- |
| Naming | `Logging/WhenWritingLogFiles/ShouldNameTheFileByStartTime` (integration), `WhenNamingLogFile/*` (unit) |
| Rollover | `WhenWritingLogFiles/ForSizeLimit` (`qmm-<start>.log`, `_001`, `_002`) |
| Retention (old files, non-matching file survives, current run survives) | `WhenCleaningOldLogFilesOnDisk/ForMixedFolder`, unit `WhenCleaningOldLogFiles/ForMixedFolder` |
| Fallback when the folder can't be written | `WhenSelectingLogFolderOnDisk/ForUnusableFolder` (fallback and no file), unit `WhenSelectingLogFolder/*` |
| A secret in the settings never appears in a log file | `WhenStartingWithSecretSettings/ShouldNotWriteTheSecret` (token in `settings.json` and `--GitHubToken=`) |
| Level applies at once | unit `WhenChangingLogLevel/ShouldApplyAtOnce` |
| Unhandled exceptions logged and flushed | unit `WhenExceptionIsUnhandled/*` |

## Verification (Linux, cloud container, SDK 10.0.404)

- `dotnet build QMM.slnx`: 0 warnings. `dotnet format --verify-no-changes --severity info`: clean.
- All default tests under `xvfb-run`: 369 total, 366 passed, 3 skipped (OS-specific), 0 failed.
- Manual run: `QMM --app-data <temp> --exit-after-startup --LogLevel=Warning` writes
  `<temp>/logs/qmm-<start>.log` with the version, OS and 16 setting lines.
- Windows and macOS: see the PR's CI.

## Decisions worth a look

- **`AddSerilog(logger, dispose: true)` vs. a provider factory.** CLAUDE.md asks for the logger to be built in the
  composition root and handed to `AddSerilog`. The logger needs the settings, which come from the container, so the
  registration uses a factory that builds it on first use and wraps it in `SerilogLoggerProvider(logger, dispose: true)`
  (what `AddSerilog` does internally). Still `new LoggerConfiguration()`, still no static `Log.Logger`. If you want the
  literal form, the alternative is a small bootstrap container just for settings; I don't think it's worth it.
- **Settings classes can't log** through `ILogger<T>` (the logger depends on settings). They report through
  `ISettingsFileReader.LastResult`, which the first entries include as a warning.
- **The first entries ignore the Log level** (Serilog level override for `StartupLogWriter`), so a file written at
  Warning still says which version and settings produced it.
- **`IGitHubTokenStatus`** returns "not set" until F17 adds protected storage and replaces the registration.
- **`ContainerTestBase.Build()`** now defaults to a temp `--app-data`: resolving any logger creates the log folder, and
  tests must not touch the real `<AppData>`.
