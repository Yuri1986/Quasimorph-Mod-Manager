using Microsoft.Extensions.Logging;

namespace QMM.Core.Logging.Models;

/// <summary>
/// One log entry as the log pane shows it.
/// </summary>
/// <param name="Timestamp">When it was written.</param>
/// <param name="Level">Its level.</param>
/// <param name="Category">The logger category (usually the class name).</param>
/// <param name="Message">The rendered message.</param>
/// <param name="Exception">The exception with stack trace, or <see langword="null" />.</param>
public sealed record LogFeedEntry(
    DateTimeOffset Timestamp,
    LogLevel Level,
    string Category,
    string Message,
    string? Exception);