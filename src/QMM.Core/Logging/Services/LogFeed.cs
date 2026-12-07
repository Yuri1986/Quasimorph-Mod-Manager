using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;

namespace QMM.Core.Logging.Services;

/// <summary>
/// <see cref="ILogFeed" /> that keeps the last <see cref="LogFeedLimits.Capacity" /> entries in memory. Register it as a
/// singleton (shared state) behind both interfaces.
/// </summary>
public sealed class LogFeed : ILogFeed, ILogFeedWriter
{
    private readonly Queue<LogFeedEntry> _entries = new(LogFeedLimits.Capacity);
    private readonly Lock _lock = new();

    /// <inheritdoc />
    public event EventHandler<LogFeedEntry>? EntryAdded;

    /// <inheritdoc />
    public IReadOnlyList<LogFeedEntry> GetRecent()
    {
        lock (_lock)
        {
            return [.. _entries];
        }
    }

    /// <inheritdoc />
    public void Add(LogFeedEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        lock (_lock)
        {
            if (_entries.Count == LogFeedLimits.Capacity)
            {
                _entries.Dequeue();
            }

            _entries.Enqueue(entry);
        }

        EntryAdded?.Invoke(this, entry);
    }
}