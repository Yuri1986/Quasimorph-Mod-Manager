using QMM.Core.Logging.Models;

namespace QMM.Core.Logging.Abstractions;

/// <summary>
/// Adds entries to the <see cref="ILogFeed" />. Used by the logging pipeline only.
/// </summary>
public interface ILogFeedWriter
{
    /// <summary>
    /// Adds <paramref name="entry" /> and raises <see cref="ILogFeed.EntryAdded" />.
    /// </summary>
    void Add(LogFeedEntry entry);
}