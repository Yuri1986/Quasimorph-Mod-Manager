namespace QMM.Core.Queue.Models;

/// <summary>
/// The content of <c>&lt;AppData&gt;/queue.json</c>: the queued items, oldest first.
/// </summary>
/// <param name="Entries">The entries.</param>
public sealed record QueueDocument(IReadOnlyList<QueueEntry> Entries);