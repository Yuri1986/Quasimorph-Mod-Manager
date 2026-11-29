using QMM.Core.GitHub.Models;
using QMM.Core.Queue.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Turns GitHub repository URLs into queue entries: one release request per repository, the asset chosen once
/// (asking when there are several, offering the source archive when there are none), and the tag, asset name and
/// release date kept in the entry. A <c>.../releases/tag/&lt;tag&gt;</c> URL makes a pinned entry.
/// </summary>
public interface IGitHubQueueCandidateResolver
{
    /// <summary>
    /// Resolves <paramref name="inputs" /> (each with <see cref="ClassifiedInput.GitHub" /> set; the same repository
    /// once).
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<GitHubQueueCandidates> ResolveAsync(IReadOnlyList<ClassifiedInput> inputs, CancellationToken cancellationToken = default);
}
