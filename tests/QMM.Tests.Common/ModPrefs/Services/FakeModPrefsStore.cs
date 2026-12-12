using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Abstractions;
using QMM.Core.ModPrefs.Models;

namespace QMM.Tests.Common.ModPrefs.Services;

/// <summary>
/// An in-memory <see cref="IModPrefsStore" />: <see cref="Current" /> is the file's content, <see langword="null" />
/// when the Game data folder isn't set. Counts the writes that changed something.
/// </summary>
public sealed class FakeModPrefsStore : IModPrefsStore
{
    /// <summary>
    /// The load order in the "file"; <see langword="null" /> means the Game data folder isn't set.
    /// </summary>
    public ModLoadOrder? Current { get; set; } = new([], []);

    /// <summary>
    /// When set, loads and updates throw it.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <summary>
    /// How many updates changed the content.
    /// </summary>
    public int WriteCount { get; private set; }

    /// <summary>
    /// When set, runs once while the next update writes, as if the user edited something meanwhile.
    /// </summary>
    public Action? DuringNextUpdate { get; set; }

    /// <inheritdoc />
    public Task<ModLoadOrder?> LoadAsync(CancellationToken cancellationToken = default) =>
        Failure is null ? Task.FromResult(Current) : Task.FromException<ModLoadOrder?>(Failure);

    /// <inheritdoc />
    public Task<ModPrefsUpdate> UpdateAsync(Func<ModLoadOrder, ModLoadOrder> change, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (Failure is not null)
        {
            return Task.FromException<ModPrefsUpdate>(Failure);
        }

        if (Current is null)
        {
            return Task.FromResult(ModPrefsUpdate.NotConfigured);
        }

        var during = DuringNextUpdate;
        DuringNextUpdate = null;
        during?.Invoke();
        var changed = change(Current);
        if (changed.Order.SequenceEqual(Current.Order, StringComparer.Ordinal)
            && changed.Disabled.SequenceEqual(Current.Disabled, StringComparer.Ordinal))
        {
            return Task.FromResult(ModPrefsUpdate.Unchanged(changed));
        }

        Current = changed;
        WriteCount++;
        return Task.FromResult(ModPrefsUpdate.Changed(changed));
    }
}