namespace QMM.Core.Queue.Models;

/// <summary>
/// The Workshop items ready to be queued, and those that can't be.
/// </summary>
/// <param name="Entries">One new entry per usable item, in the order asked.</param>
/// <param name="Rejected">Items Steam doesn't have or that belong to another game.</param>
/// <param name="Warning">Set when Steam couldn't be asked: the items are queued without titles.</param>
public sealed record WorkshopQueueCandidates(
    IReadOnlyList<QueueEntry> Entries,
    IReadOnlyList<RejectedInput> Rejected,
    string? Warning);