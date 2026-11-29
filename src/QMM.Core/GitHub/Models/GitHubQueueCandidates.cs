using QMM.Core.Queue.Models;

namespace QMM.Core.GitHub.Models;

/// <summary>
/// The GitHub repositories ready to be queued, and those that can't be.
/// </summary>
/// <param name="Entries">One new entry per usable repository, in the order asked.</param>
/// <param name="Rejected">Repositories without a usable release, with the reason.</param>
public sealed record GitHubQueueCandidates(IReadOnlyList<QueueEntry> Entries, IReadOnlyList<RejectedInput> Rejected);
