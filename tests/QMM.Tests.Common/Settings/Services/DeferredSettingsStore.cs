using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Common.Settings.Services;

/// <summary>
/// An <see cref="ISettingsStore" /> that keeps the file in memory and runs each change only when the test calls
/// <see cref="RunPending" />, as the real store runs it later, after its own awaits (possibly on a pool thread).
/// </summary>
public sealed class DeferredSettingsStore : ISettingsStore
{
    private readonly Queue<(Func<SettingsFile, SettingsFile> Change, TaskCompletionSource Saved)> _pending = new();

    /// <summary>
    /// What the file holds.
    /// </summary>
    public SettingsFile Current { get; private set; } = new();

    /// <summary>
    /// How many changes wait for <see cref="RunPending" />.
    /// </summary>
    public int PendingCount => _pending.Count;

    /// <inheritdoc />
    public Task<SettingsFile> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Current);

    /// <inheritdoc />
    public Task UpdateAsync(Func<SettingsFile, SettingsFile> change, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(change);
        var saved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending.Enqueue((change, saved));
        return saved.Task;
    }

    /// <summary>
    /// Runs the waiting changes in order and completes their saves.
    /// </summary>
    public void RunPending()
    {
        while (_pending.TryDequeue(out var pending))
        {
            Current = pending.Change(Current);
            pending.Saved.SetResult();
        }
    }
}