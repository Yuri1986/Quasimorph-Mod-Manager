using System.Globalization;
using System.Text;

using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Services;

using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace QMM.Platform.Shared.Logging.Services;

/// <summary>
/// Builds QMM's Serilog logger: the run's log file (named by <see cref="ILogSession" />, continued in <c>_001</c>,
/// <c>_002</c>, ... at the size limit) plus any extra sinks such as the log feed. Serilog's own retention is off;
/// <see cref="ILogRetentionCleaner" /> handles all runs' files at startup.
/// </summary>
public sealed class SerilogLoggerBuilder
{
    /// <summary>
    /// Timestamp in ISO 8601 with UTC offset, level, category, message, exception with stack trace.
    /// </summary>
    public const string OutputTemplate =
        "{Timestamp:yyyy-MM-ddTHH:mm:ss.fffzzz} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}";

    private static readonly string StartupCategory = typeof(StartupLogWriter).FullName!;

    private readonly ILogSession _session;
    private readonly LoggingLevelSwitch _levelSwitch;
    private readonly IEnumerable<ILogEventSink> _sinks;

    public SerilogLoggerBuilder(ILogSession session, LoggingLevelSwitch levelSwitch, IEnumerable<ILogEventSink> sinks)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(levelSwitch);
        ArgumentNullException.ThrowIfNull(sinks);
        _session = session;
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
        if (_session.FilePath is { } path)
        {
            configuration.WriteTo.File(
                path,
                formatProvider: CultureInfo.InvariantCulture,
                outputTemplate: OutputTemplate,
                fileSizeLimitBytes: _session.FileSizeLimitBytes,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: null,
                encoding: new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }

        foreach (var sink in _sinks)
        {
            configuration.WriteTo.Sink(sink);
        }

        return configuration.CreateLogger();
    }
}