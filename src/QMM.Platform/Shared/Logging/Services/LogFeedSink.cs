using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;

using Serilog.Core;
using Serilog.Events;

namespace QMM.Platform.Shared.Logging.Services;

/// <summary>
/// Serilog sink that hands each entry to the <see cref="ILogFeed" /> for the log pane.
/// </summary>
public sealed class LogFeedSink : ILogEventSink
{
    private readonly ILogFeedWriter _feed;

    public LogFeedSink(ILogFeedWriter feed)
    {
        ArgumentNullException.ThrowIfNull(feed);
        _feed = feed;
    }

    /// <inheritdoc />
    public void Emit(LogEvent logEvent)
    {
        ArgumentNullException.ThrowIfNull(logEvent);

        var category = logEvent.Properties.TryGetValue("SourceContext", out var value)
                       && value is ScalarValue { Value: string context }
            ? context
            : string.Empty;
        _feed.Add(new LogFeedEntry(
            logEvent.Timestamp,
            ToLogLevel(logEvent.Level),
            category,
            logEvent.RenderMessage(CultureInfo.InvariantCulture),
            logEvent.Exception?.ToString()));
    }

    private static LogLevel ToLogLevel(LogEventLevel level) => level switch
    {
        LogEventLevel.Verbose => LogLevel.Trace,
        LogEventLevel.Debug => LogLevel.Debug,
        LogEventLevel.Information => LogLevel.Information,
        LogEventLevel.Warning => LogLevel.Warning,
        LogEventLevel.Error => LogLevel.Error,
        _ => LogLevel.Critical,
    };
}