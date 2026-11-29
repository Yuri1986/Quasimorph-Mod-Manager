using QMM.Core.Logging.Models;

namespace QMM.Core.Logging.Abstractions;

/// <summary>
/// The live log entries, for the log pane. Holds the most recent entries and announces new ones.
/// </summary>
public interface ILogFeed
{
    /// <summary>
    /// Raised for each new entry, on the thread that logged it.
    /// </summary>
    event EventHandler<LogFeedEntry>? EntryAdded;

    /// <summary>
    /// A snapshot of the most recent entries, oldest first.
    /// </summary>
    IReadOnlyList<LogFeedEntry> GetRecent();
}