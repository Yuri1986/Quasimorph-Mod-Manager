using QMM.App.Library.Abstractions;
using QMM.App.Library.Models;
using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Abstractions;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IStagedLoadOrder" /> over <see cref="ILoadOrderStaging" />. Use it on the UI thread.
/// </summary>
public sealed class StagedLoadOrder : IStagedLoadOrder
{
    // The load order in modprefs.json at the last scan or save, or null when it isn't known.
    private ModLoadOrder? _saved;
    private readonly ILoadOrderStaging _staging;

    public StagedLoadOrder(ILoadOrderStaging staging)
    {
        ArgumentNullException.ThrowIfNull(staging);
        _staging = staging;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public ModLoadOrder? Staged
    {
        get;
        private set
        {
            field = value;
            Revision++;
        }
    }

    /// <inheritdoc />
    public int Revision { get; private set; }

    /// <inheritdoc />
    public IReadOnlyList<string> Installed { get; private set; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> ActiveNames { get; private set; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> SavedActiveNames { get; private set; } = [];

    /// <inheritdoc />
    public int ChangeCount => OrderChangeCount + ListChangeCount;

    /// <inheritdoc />
    public bool HasChanges => ChangeCount > 0;

    /// <inheritdoc />
    public int OrderChangeCount { get; private set; }

    /// <inheritdoc />
    public bool HasOrderChanges => OrderChangeCount > 0;

    /// <inheritdoc />
    public int ListChangeCount { get; private set; }

    /// <inheritdoc />
    public void SetListChanges(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (count == ListChangeCount)
        {
            return;
        }

        ListChangeCount = count;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Reset(ModLoadOrder? saved, IReadOnlyList<string> installed, StagedEdits edits)
    {
        ArgumentNullException.ThrowIfNull(installed);

        var keep = edits == StagedEdits.Keep && HasOrderChanges && saved is not null;
        _saved = saved;
        Installed = installed;
        Staged = keep && Staged is not null && saved is not null ? WithEntriesOf(Staged, saved) : saved;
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
    public ModLoadOrder? ToSave() => Staged is null ? null : _staging.Normalize(Staged, Installed);

    /// <inheritdoc />
    public void MarkSaved(ModLoadOrder written, int basis)
    {
        ArgumentNullException.ThrowIfNull(written);

        _saved = written;

        // Every change of the staged load order moves the revision on, so another revision means edits came in while
        // the file was written: they stay staged, counted against the order just written.
        if (Revision == basis)
        {
            Staged = written;
        }

        Recalculate();
    }

    /// <inheritdoc />
    public void Restore()
    {
        Staged = _saved;
        Recalculate();
    }

    private void Recalculate()
    {
        ActiveNames = Staged is null ? [] : _staging.ActiveNames(Staged, Installed);
        SavedActiveNames = _saved is null ? [] : _staging.ActiveNames(_saved, Installed);
        OrderChangeCount = _saved is null || Staged is null ? 0 : _staging.CountChanges(_saved, Staged, Installed);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // The kept edits plus the file's entries for mods they don't mention: a mod installed since the edits were staged
    // joins the load order as the installer wrote it (at the end, inactive) instead of counting as active.
    private static ModLoadOrder WithEntriesOf(ModLoadOrder staged, ModLoadOrder saved)
    {
        var known = new HashSet<string>(staged.Order.Concat(staged.Disabled), StringComparer.Ordinal);
        var order = saved.Order.Where(name => !known.Contains(name)).ToList();
        var disabled = saved.Disabled.Where(name => !known.Contains(name)).ToList();
        return order.Count == 0 && disabled.Count == 0
            ? staged
            : new ModLoadOrder([.. staged.Order, .. order], [.. staged.Disabled, .. disabled]);
    }
}