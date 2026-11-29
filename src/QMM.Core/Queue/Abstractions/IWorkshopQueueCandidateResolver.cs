using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Abstractions;

/// <summary>
/// Turns Workshop IDs into queue entries with their titles, through one batched details call. Collections are expanded
/// before this step (F13b), so every ID here is treated as an item.
/// </summary>
public interface IWorkshopQueueCandidateResolver
{
    /// <summary>
    /// Asks Steam about <paramref name="ids" /> (duplicates once). Items Steam doesn't have, or that belong to another
    /// game, are rejected. When Steam can't be asked, every item is still returned, without a title, with a warning.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<WorkshopQueueCandidates> ResolveAsync(IReadOnlyList<ulong> ids, CancellationToken cancellationToken = default);
}