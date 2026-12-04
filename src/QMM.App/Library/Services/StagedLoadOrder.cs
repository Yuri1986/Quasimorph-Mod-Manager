using QMM.App.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Abstractions;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IStagedLoadOrder" /> over <see cref="ILoadOrderStaging" />. Use it on the UI thread.
/// </summary>
public sealed class StagedLoadOrder(ILoadOrderStaging staging) : IStagedLoadOrder
{
    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public ModLoadOrder? Saved { get; private set; }

    /// <inheritdoc />
    public ModLoadOrder? Staged { get; private set; }

    /// <inheritdoc />
    public IReadOnlyList<string> Installed { get; private set; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> ActiveNames { get; private set; } = [];

    /// <inheritdoc />
    public int ChangeCount { get; private set; }

    /// <inheritdoc />
    public bool HasChanges => ChangeCount > 0;

    /// <inheritdoc />
    public void Reset(ModLoadOrder? saved, IReadOnlyList<string> installed, bool keepChanges)
    {
        ArgumentNullException.ThrowIfNull(installed);

        var keep = keepChanges && HasChanges && saved is not null;
        Saved = saved;
        Installed = installed;
        Staged = keep ? Staged : saved;
        Recalculate();
    }

    /// <inheritdoc />
    public void Edit(Func<ModLoadOrder, ModLoadOrder> edit)
    {
        ArgumentNullException.ThrowIfNull(edit);

        if (Staged is null)
        {
            return;
        }

        Staged = edit(Staged);
        Recalculate();
    }

    /// <inheritdoc />
    public ModLoadOrder? ToSave() => Staged is null ? null : staging.Normalize(Staged, Installed);

    /// <inheritdoc />
    public void MarkSaved(ModLoadOrder written)
    {
        ArgumentNullException.ThrowIfNull(written);

        Saved = written;
        Staged = written;
        Recalculate();
    }

    /// <inheritdoc />
    public void Restore()
    {
        Staged = Saved;
        Recalculate();
    }

    private void Recalculate()
    {
        ActiveNames = Staged is null ? [] : staging.ActiveNames(Staged, Installed);
        ChangeCount = Saved is null || Staged is null ? 0 : staging.CountChanges(Saved, Staged, Installed);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}