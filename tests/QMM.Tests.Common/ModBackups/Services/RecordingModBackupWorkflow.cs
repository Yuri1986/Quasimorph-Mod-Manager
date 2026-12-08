using QMM.App.ModBackups.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Tests.Common.ModBackups.Services;

/// <summary>
/// An <see cref="IModBackupWorkflow" /> that records the mods it was asked to back up and answers that it backed up
/// every one.
/// </summary>
public sealed class RecordingModBackupWorkflow : IModBackupWorkflow
{
    /// <summary>
    /// The lists of mods asked to be backed up together, oldest first.
    /// </summary>
    public List<IReadOnlyList<InstalledMod>> Requests { get; } = [];

    /// <inheritdoc />
    public Task<int> BackUpAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default)
    {
        Requests.Add([.. mods]);
        return Task.FromResult(mods.Count);
    }
}