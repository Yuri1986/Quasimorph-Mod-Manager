using QMM.App.ModUpdates.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Tests.Common.ModUpdates.Services;

/// <summary>
/// An <see cref="IModPinWorkflow" /> that records each call as <c>Pin:&lt;folder&gt;</c> or <c>Unpin:&lt;folder&gt;</c>.
/// </summary>
public sealed class RecordingModPinWorkflow : IModPinWorkflow
{
    private readonly List<string> _calls = [];

    /// <summary>
    /// The calls, in order.
    /// </summary>
    public IReadOnlyList<string> Calls => _calls;

    /// <inheritdoc />
    public Task PinAsync(InstalledMod mod, CancellationToken cancellationToken = default)
    {
        _calls.Add("Pin:" + mod.Folder);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task UnpinAsync(InstalledMod mod, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        _calls.Add("Unpin:" + mod.Folder);
        return Task.CompletedTask;
    }
}