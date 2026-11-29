namespace QMM.Core.Queue.Models;

/// <summary>
/// What <c>IDownloadQueue.AddAsync</c> did.
/// </summary>
/// <param name="Added">The entries that joined the queue.</param>
/// <param name="AlreadyQueued">The entries that were already queued and were left as they were.</param>
public sealed record QueueAddResult(IReadOnlyList<QueueEntry> Added, IReadOnlyList<QueueEntry> AlreadyQueued);