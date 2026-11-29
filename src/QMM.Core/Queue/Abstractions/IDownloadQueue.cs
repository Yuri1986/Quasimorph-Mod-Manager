using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Abstractions;

/// <summary>
/// The download queue, kept in <c>&lt;AppData&gt;/queue.json</c> so it survives a restart (spec "Download queue").
/// Each change is saved at once. Thread-safe.
/// </summary>
public interface IDownloadQueue
{
    /// <summary>
    /// Raised after the entries changed, on the thread that changed them.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// The entries, oldest first. Empty until <see cref="LoadAsync" /> (or the first change) has read the file.
    /// </summary>
    IReadOnlyList<QueueEntry> Entries { get; }

    /// <summary>
    /// Why <c>queue.json</c> couldn't be used (moved aside as corrupt, or written by a newer QMM), or
    /// <see langword="null" />.
    /// </summary>
    string? Problem { get; }

    /// <summary>
    /// Reads <c>queue.json</c> once; later calls do nothing. A missing file is an empty queue. A corrupt file is moved
    /// aside and the queue starts empty. A file written by a newer QMM is left alone, and the queue isn't saved
    /// during this run.
    /// </summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Appends the entries whose item isn't queued yet (by <see cref="QueueEntry.Key" />); the others are reported
    /// and left as they were.
    /// </summary>
    Task<QueueAddResult> AddAsync(IEnumerable<QueueEntry> entries, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the entries with the given keys.
    /// </summary>
    Task RemoveAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes every entry.
    /// </summary>
    Task ClearAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks the entry with <paramref name="key" /> as failed with <paramref name="error" />; it stays queued.
    /// </summary>
    Task MarkFailedAsync(string key, string error, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears the error of the entry with <paramref name="key" />, so it shows as queued again.
    /// </summary>
    Task MarkQueuedAsync(string key, CancellationToken cancellationToken = default);
}