using QMM.App.Library.Abstractions;
using QMM.App.Library.Models;
using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="ILibrarySelection" /> over the two lists' selected rows. Keeps state that belongs to one library (the
/// lists and whether it is syncing them), so the library creates it through <see cref="ILibrarySelectionFactory" />.
/// </summary>
public sealed class LibrarySelection : ILibrarySelection
{
    private readonly ModListViewModel _inactive;
    private readonly ModListViewModel _active;
    private bool _syncing;
    private bool _disposed;

    public LibrarySelection(ModListViewModel inactive, ModListViewModel active)
    {
        ArgumentNullException.ThrowIfNull(inactive);
        ArgumentNullException.ThrowIfNull(active);
        _inactive = inactive;
        _active = active;
        _inactive.SelectionChanged += OnInactiveSelectionChanged;
        _active.SelectionChanged += OnActiveSelectionChanged;
    }

    /// <inheritdoc />
    public event EventHandler? SelectionChanged;

    /// <inheritdoc />
    public event EventHandler<ModRowViewModel>? RowChosen;

    /// <inheritdoc />
    public void SelectAlone(ModRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        (row.IsActive ? _inactive : _active).SelectedRows.Clear();
        (row.IsActive ? _active : _inactive).Select([row]);
    }

    /// <inheritdoc />
    public IReadOnlyList<ModRowViewModel> Targets(bool active, ModRowViewModel? selected)
    {
        var list = active ? _active : _inactive;
        var rows = list.SelectedInListOrder().Where(row => row.CanBeActive).ToList();
        if (rows.Count == 0 && selected is { CanBeActive: true } && selected.IsActive == active)
        {
            rows.Add(selected);
        }

        return rows;
    }

    /// <inheritdoc />
    public IReadOnlyList<ModRowViewModel> RowsToRemove(ModRowViewModel? selected) =>
        _inactive.SelectedRows.Count > 0 ? _inactive.SelectedInListOrder()
        : _active.SelectedRows.Count > 0 ? _active.SelectedInListOrder()
        : selected is not null ? [selected]
        : [];

    /// <inheritdoc />
    public LibrarySelectionSnapshot Capture(ModRowViewModel? selected) =>
        new(
            selected?.Folder,
            _inactive.SelectedRows.Select(row => row.Folder).ToHashSet(StringComparer.Ordinal),
            _active.SelectedRows.Select(row => row.Folder).ToHashSet(StringComparer.Ordinal));

    /// <inheritdoc />
    public ModRowViewModel? Restore(IReadOnlyList<ModRowViewModel> rows, LibrarySelectionSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(snapshot);
        _inactive.Select(rows.Where(row => snapshot.InactiveFolders.Contains(row.Folder)));
        _active.Select(rows.Where(row => snapshot.ActiveFolders.Contains(row.Folder)));
        return rows.FirstOrDefault(row => row.Folder == snapshot.SelectedFolder);
    }

    /// <inheritdoc />
    public void Clear()
    {
        _syncing = true;
        try
        {
            _inactive.SelectedRows.Clear();
            _active.SelectedRows.Clear();
            _inactive.SetRows([]);
            _active.SetRows([]);
        }
        finally
        {
            _syncing = false;
        }
    }

    /// <summary>
    /// Stops listening to the lists.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _inactive.SelectionChanged -= OnInactiveSelectionChanged;
        _active.SelectionChanged -= OnActiveSelectionChanged;
    }

    private void OnInactiveSelectionChanged(object? sender, EventArgs e) => OnListSelectionChanged(_inactive, _active);

    private void OnActiveSelectionChanged(object? sender, EventArgs e) => OnListSelectionChanged(_active, _inactive);

    private void OnListSelectionChanged(ModListViewModel list, ModListViewModel other)
    {
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        if (_syncing || list.SelectedRows.Count == 0)
        {
            return;
        }

        _syncing = true;
        try
        {
            other.SelectedRows.Clear();
            RowChosen?.Invoke(this, list.SelectedRows[^1]);
        }
        finally
        {
            _syncing = false;
        }
    }
}