using QMM.App.ModUpdates.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Tests.Common.ModUpdates.Services;

/// <summary>
/// An <see cref="IModUpdateWorkflow" /> that records each call by name (for example "Check" or "Update:&lt;folder&gt;")
/// and reports <see cref="ProgressSteps" />.
/// </summary>
public sealed class RecordingModUpdateWorkflow : IModUpdateWorkflow
{
    private readonly List<string> _calls = [];

    /// <summary>
    /// The calls, in order: <c>CheckOnStartup</c>, <c>Check</c>, <c>UpdateAll</c>, <c>SyncAllUnknown</c>, <c>OfferSyncAfterSetup</c>,
    /// <c>Update:&lt;folders&gt;</c> and <c>Sync:&lt;folders&gt;</c>.
    /// </summary>
    public IReadOnlyList<string> Calls => _calls;

    /// <summary>
    /// The steps reported to the progress of every call, in order.
    /// </summary>
    public IReadOnlyList<string> ProgressSteps { get; set; } = [];

    /// <summary>
    /// Completes every call when set; until then each call finishes at once.
    /// </summary>
    public TaskCompletionSource? Gate { get; set; }

    /// <inheritdoc />
    public Task CheckOnStartupAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        RecordAsync("CheckOnStartup", progress);

    /// <inheritdoc />
    public Task CheckAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        RecordAsync("Check", progress);

    /// <inheritdoc />
    public Task UpdateAllAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        RecordAsync("UpdateAll", progress);

    /// <inheritdoc />
    public Task UpdateAsync(IReadOnlyList<InstalledMod> mods, IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        RecordAsync("Update:" + string.Join(",", mods.Select(mod => mod.Folder)), progress);

    /// <inheritdoc />
    public Task SyncAsync(IReadOnlyList<InstalledMod> mods, IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        RecordAsync("Sync:" + string.Join(",", mods.Select(mod => mod.Folder)), progress);

    /// <inheritdoc />
    public Task SyncAllUnknownAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        RecordAsync("SyncAllUnknown", progress);

    /// <inheritdoc />
    public Task OfferSyncAfterSetupAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        RecordAsync("OfferSyncAfterSetup", progress);

    private async Task RecordAsync(string call, IProgress<string>? progress)
    {
        _calls.Add(call);
        foreach (var step in ProgressSteps)
        {
            progress?.Report(step);
        }

        if (Gate is { } gate)
        {
            await gate.Task;
        }
    }
}