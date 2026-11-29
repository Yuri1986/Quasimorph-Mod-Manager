using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;

namespace QMM.Tests.Common.Installation.Services;

/// <summary>
/// <see cref="IDuplicateResolver" /> that records each conflict and gives one fixed answer.
/// </summary>
public sealed class ScriptedDuplicateResolver : IDuplicateResolver
{
    /// <summary>
    /// The answer to every conflict.
    /// </summary>
    public DuplicateResolution Answer { get; set; } = DuplicateResolution.KeepBoth;

    /// <summary>
    /// The conflicts asked about, in order.
    /// </summary>
    public List<DuplicateConflict> Conflicts { get; } = [];

    /// <inheritdoc />
    public Task<DuplicateResolution> ResolveAsync(DuplicateConflict conflict, CancellationToken cancellationToken = default)
    {
        Conflicts.Add(conflict);
        return Task.FromResult(Answer);
    }
}