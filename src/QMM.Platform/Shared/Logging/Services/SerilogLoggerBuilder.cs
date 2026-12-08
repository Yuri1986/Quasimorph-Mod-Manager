using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Services;

using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace QMM.Platform.Shared.Logging.Services;

/// <summary>
/// Builds QMM's Serilog logger over the registered sinks: the run's log file (<see cref="LogFileSink" />) and
/// the log feed. Serilog's own retention is off; <see cref="ILogRetentionCleaner" /> handles all runs' files at startup.
/// </summary>
public sealed class SerilogLoggerBuilder
{
    /// <summary>
    /// Timestamp in ISO 8601 with UTC offset, level, category, message, exception with stack trace.
    /// </summary>
    public const string OutputTemplate =
        "{Timestamp:yyyy-MM-ddTHH:mm:ss.fffzzz} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}";

    private static readonly string StartupCategory = typeof(StartupLogWriter).FullName!;

    private readonly LoggingLevelSwitch _levelSwitch;
    private readonly IEnumerable<ILogEventSink> _sinks;

    public SerilogLoggerBuilder(LoggingLevelSwitch levelSwitch, IEnumerable<ILogEventSink> sinks)
    {
        ArgumentNullException.ThrowIfNull(levelSwitch);
        ArgumentNullException.ThrowIfNull(sinks);
        _levelSwitch = levelSwitch;
        _sinks = sinks;
    }

    /// <summary>
    /// Creates the logger. The caller owns it.
    /// </summary>
    public Logger Build()
    {
        // The first entries (version, OS, settings) belong in every file, whatever the Log level setting says.
        var configuration = new LoggerConfiguration()
            .MinimumLevel.ControlledBy(_levelSwitch)
            .MinimumLevel.Override(StartupCategory, LogEventLevel.Information);
        foreach (var sink in _sinks)
        {
            configuration.WriteTo.Sink(sink);
        }

        return configuration.CreateLogger();
    }
}