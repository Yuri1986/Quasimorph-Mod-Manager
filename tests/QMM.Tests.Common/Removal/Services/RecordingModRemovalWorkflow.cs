using QMM.App.Removal.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Tests.Common.Removal.Services;

/// <summary>
/// An <see cref="IModRemovalWorkflow" /> that records the mods it was asked to remove and answers
/// <see cref="Result" />.
/// </summary>
public sealed class RecordingModRemovalWorkflow : IModRemovalWorkflow
{
    private readonly List<InstalledMod> _requests = [];

    /// <summary>
    /// The answer to every request: <see langword="true" /> (removed) by default.
    /// </summary>
    public bool Result { get; set; } = true;

    /// <summary>
    /// The mods asked to be removed, oldest first.
    /// </summary>
    public IReadOnlyList<InstalledMod> Requests => _requests;

    /// <inheritdoc />
    public Task<bool> RemoveAsync(InstalledMod mod, CancellationToken cancellationToken = default)
    {
        _requests.Add(mod);
        return Task.FromResult(Result);
    }

    /// <inheritdoc />
    public Task<int> RemoveAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default)
    {
        BatchRequests.Add([.. mods]);
        return Task.FromResult(Result ? mods.Count : 0);
    }

    /// <summary>
    /// The lists of mods asked to be removed together, oldest first.
    /// </summary>
    public List<IReadOnlyList<InstalledMod>> BatchRequests { get; } = [];
}