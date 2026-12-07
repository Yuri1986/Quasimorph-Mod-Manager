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
    public ModLoadOrder? Staged { get; private set; }

    /// <inheritdoc />
    public IReadOnlyList<string> Installed { get; private set; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> ActiveNames { get; private set; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> SavedActiveNames { get; private set; } = [];

    /// <inheritdoc />
    public int ChangeCount { get; private set; }

    /// <inheritdoc />
    public bool HasChanges => ChangeCount > 0;

    /// <inheritdoc />
    public void Reset(ModLoadOrder? saved, IReadOnlyList<string> installed, StagedEdits edits)
    {
        ArgumentNullException.ThrowIfNull(installed);

        var keep = edits == StagedEdits.Keep && HasChanges && saved is not null;
        _saved = saved;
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
    public ModLoadOrder? ToSave() => Staged is null ? null : _staging.Normalize(Staged, Installed);

    /// <inheritdoc />
    public void MarkSaved(ModLoadOrder written, ModLoadOrder basis)
    {
        ArgumentNullException.ThrowIfNull(written);
        ArgumentNullException.ThrowIfNull(basis);

        _saved = written;

        // An edit that changes anything replaces the staged instance, so a different instance means edits came in while
        // the file was written: they stay staged, counted against the order just written.
        if (ReferenceEquals(Staged, basis))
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
        ChangeCount = _saved is null || Staged is null ? 0 : _staging.CountChanges(_saved, Staged, Installed);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}