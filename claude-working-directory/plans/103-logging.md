# 103 — Logging (F03): plan

2026-11-29 · brief: `plans/001-features.md` → F03 · spec: "Logging", settings table (log rows) · CLAUDE.md: Logging

## Approach

Serilog behind `ILogger<T>`, split so that the logic is testable without Serilog and Serilog stays out of QMM.Core.

| Piece | Project / folder | Lifetime |
| --- | --- | --- |
| `ILogFileNaming` / `LogFileNaming`: `qmm-<yyyyMMdd>T<HHmmss>Z.log`, pattern match, "belongs to this run" | Core `Logging/` | transient |
| `ILogTargetSelector` / `LogTargetSelector`: Log folder setting → `<AppData>/logs` → no file, never throws | Core | transient |
| `ILogSession` / `LogSession`: start time, chosen folder (+ fallback reason for F06's status bar), file path, size limit; fixed at first resolve so folder and size apply next start | Core | singleton |
| `ILogRetentionCleaner` / `LogRetentionCleaner`: deletes `qmm-*.log` older than the retention by last write time; never the current run's files or non-matching files | Core | transient |
| `IStartupLogWriter` / `StartupLogWriter`: version, OS, RID, .NET, each setting by name; GitHub token only as set / not set (`IGitHubTokenStatus`, placeholder until F17) | Core | transient |
| `ILoggingStartup` / `LoggingStartup`: first entries, then cleanup; never throws | Core | transient |
| `ILogFeed` + `ILogFeedWriter` / `LogFeed`: last 1000 entries + `EntryAdded` event, for F06's log pane | Core | singleton |
| `IRuntimeInfo` / `RuntimeInfo` | Core `Host/` / Platform `Shared/Host` | transient |
| `SerilogLoggerBuilder`: `new LoggerConfiguration()`, file sink + extra `ILogEventSink`s, level switch | Platform `Shared/Logging` | transient |
| `SettingsLevelSwitch : LoggingLevelSwitch`: follows `IOptionsMonitor<QmmSettings>.OnChange`, so a new level applies at once | Platform | singleton (subscription) |
| `LogFeedSink : ILogEventSink` → `ILogFeedWriter` | Platform | singleton |
| `SerilogLoggerProvider(logger, dispose: true)` as the only `ILoggerProvider`; MEL minimum level Trace (the switch decides) | Platform | singleton |
| `ILogFlusher` / `SerilogLogFlusher`: disposes the provider (flush + close) | Core / Platform | transient |
| `IUnhandledExceptionLogger` / `UnhandledExceptionLogger`: UI thread (Avalonia dispatcher) Critical, unobserved tasks Error, process Critical/Error; flush when terminating; a UI exception isn't logged twice | App `Logging/` | singleton (subscriptions) |

Registration: `AddQmmLogging()` (Core), `AddQmmPlatformLogging()` (Platform), `AddQmmAppLogging()` (App), three lines in
`CompositionRoot`. `App.OnFrameworkInitializationCompleted` attaches the unhandled-exception logger and runs
`ILoggingStartup` right after building the container.

## Serilog's naming

With `RollingInterval.Infinite` and `rollOnFileSizeLimit: true`, Serilog's file sink names the files
`<path>`, `<path-stem>_001<ext>`, `_002`, ... which is exactly the spec's pattern, so no custom sink is needed. Its own
retention (`retainedFileCountLimit`) only sees the current run's files and would delete this run's early files after
31 rollovers, so it is turned off (`null`) and `LogRetentionCleaner` handles retention for all runs.

## Decisions

- **Logger built inside the container, not before it.** The file path, size limit and level come from settings, which
  are resolved from the container. The provider is registered with a factory that calls
  `new SerilogLoggerProvider(builder.Build(), dispose: true)`: this is what `AddSerilog(logger, dispose: true)` does,
  without needing the logger before the container exists. Consequence: classes on the settings path
  (`SettingsFileReader`, configuration) must not take an `ILogger<T>`, or resolving would loop. They report through
  `ISettingsFileReader.LastResult`, which `StartupLogWriter` logs as a warning.
- **First entries whatever the level.** `MinimumLevel.Override` for `StartupLogWriter`'s category keeps them at
  Information even when Log level is Warning or Error, so every file has them.
- **Timestamps** are the local time with its UTC offset (`yyyy-MM-ddTHH:mm:ss.fffzzz`), formatted with the invariant
  culture. The file name stays UTC.
- **Fallback trigger:** a relative path, a folder that can't be created, or one that fails `IWriteAccessProbe`.
- **CA1873:** log calls with computed arguments are wrapped in `IsEnabled`, as in the existing code.

## Tests

Unit (`QMM.Tests.Unit/Logging`): naming, retention with the fake file system, target selection and fallback, session
fixed at start, startup entries and token redaction (`FakeLogger`), feed capacity and event, Serilog event mapping,
level switch, unhandled-exception logging, logging startup never throws; container resolves Serilog as the only
provider. Integration (`QMM.Tests.Integration/Logging`): real file name and entry format, `_001`/`_002` rollover,
retention on disk, fallback when the folder path is taken by a file (works as root, unlike read-only permissions),
and a full container with a token in `settings.json` and on the command line at Log level Error: the startup entries
are written and the token never appears.
