using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Abstractions;

/// <summary>
/// Which queue entries the running "Download and install" is waiting on or downloading, by
/// <see cref="QueueEntry.Key" />, so the queue's tiles can show it. Kept in memory only. Thread-safe.
/// </summary>
public interface IQueueActivity
{
    /// <summary>
    /// Raised after an entry's activity changed, on the thread that changed it.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// The activity of the entry with <paramref name="key" />, or <see langword="null" /> when the run isn't working
    /// on it.
    /// </summary>
    QueueEntryActivity? Of(string key);

    /// <summary>
    /// Sets the activity of the entries with <paramref name="keys" />.
    /// </summary>
    void Set(IEnumerable<string> keys, QueueEntryActivity activity);

    /// <summary>
    /// Forgets the activity of the entry with <paramref name="key" /> (it was installed, failed or cancelled).
    /// </summary>
    void Clear(string key);

    /// <summary>
    /// Forgets every entry's activity (the run has ended).
    /// </summary>
    void ClearAll();
}