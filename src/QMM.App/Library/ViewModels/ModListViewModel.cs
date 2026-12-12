using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Library.Abstractions;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// The Inactive or the Active list of the main window: its rows, the live search over them (title, UniqueModName,
/// source with the Workshop ID) and the selected rows. The library view model fills it with every row in list order and
/// acts on the selection. The Inactive list is also the list its sort menu sorts (<see cref="ISortableModList" />).
/// </summary>
public sealed partial class ModListViewModel : ObservableObject, ISortableModList
{
    private IReadOnlyList<ModRowViewModel> _given = [];
    private IReadOnlyList<ModRowViewModel> _all = [];
    private Func<IReadOnlyList<ModRowViewModel>, IReadOnlyList<ModRowViewModel>>? _ordering;
    private bool _refilling;

    /// <param name="emptyText">What the list says when it has no rows at all.</param>
    public ModListViewModel(string emptyText)
    {
        EmptyText = emptyText;
        ClearSearchCommand = new RelayCommand(() => SearchText = string.Empty);
        SelectedRows.CollectionChanged += OnSelectedRowsChanged;
    }

    /// <summary>
    /// Raised when the user changes the selection (not when a refill restores it).
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    /// The list's sort menu, when it has one (the Inactive list, issue #177); <see langword="null" /> hides it.
    /// </summary>
    [ObservableProperty]
    public partial InactiveSortViewModel? Sort { get; set; }

    /// <summary>
    /// The rows that match the search, in list order.
    /// </summary>
    public ObservableCollection<ModRowViewModel> Rows { get; } = [];

    /// <summary>
    /// The selected rows (Ctrl+click and Shift+click select several).
    /// </summary>
    public ObservableCollection<ModRowViewModel> SelectedRows { get; } = [];

    /// <summary>
    /// The search text; the list filters on every keystroke.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFiltered))]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>
    /// Whether a search is filtering the list (drag and drop is off then).
    /// </summary>
    public bool IsFiltered => !string.IsNullOrWhiteSpace(SearchText);

    /// <summary>
    /// The number of rows before filtering.
    /// </summary>
    public int TotalCount => _all.Count;

    /// <summary>
    /// "3 of 12" while filtering.
    /// </summary>
    public string CountText => string.Create(CultureInfo.CurrentCulture, $"{Rows.Count} of {_all.Count}");

    /// <summary>
    /// Whether nothing is shown.
    /// </summary>
    public bool IsEmpty => Rows.Count == 0;

    /// <summary>
    /// What an empty list says: that nothing matches the search, or the list's own text.
    /// </summary>
    public string EmptyText { get => IsFiltered ? $"No mod matches “{SearchText.Trim()}”." : field; private set; }

    /// <summary>
    /// Whether more than one row is selected, which shows the selection bar.
    /// </summary>
    public bool HasMultiSelection => SelectedRows.Count > 1;

    /// <summary>
    /// The selection bar's text: "3 mods selected".
    /// </summary>
    public string SelectionText =>
        string.Create(CultureInfo.CurrentCulture, $"{SelectedRows.Count} mods selected");

    /// <summary>
    /// The number of selected mods that Sync applies to (unknown baseline).
    /// </summary>
    public int SyncableCount => SelectedRows.Count(row => row.CanSync);

    /// <summary>
    /// The selection bar's Sync label: "Sync (2)".
    /// </summary>
    public string SyncText => string.Create(CultureInfo.CurrentCulture, $"Sync ({SyncableCount})");

    /// <summary>
    /// The selection bar's Remove label: "Remove (3)...".
    /// </summary>
    public string RemoveText => string.Create(CultureInfo.CurrentCulture, $"Remove ({SelectedRows.Count})...");

    /// <summary>
    /// The × in the search box, and Esc: clears the search.
    /// </summary>
    public IRelayCommand ClearSearchCommand { get; }

    /// <summary>
    /// Changes what the list says when it has no rows at all.
    /// </summary>
    public void SetEmptyText(string emptyText)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(emptyText);
        EmptyText = emptyText;
        OnPropertyChanged(nameof(EmptyText));
    }

    /// <summary>
    /// The selected rows in list order.
    /// </summary>
    public IReadOnlyList<ModRowViewModel> SelectedInListOrder() => [.. _all.Where(SelectedRows.Contains)];

    /// <summary>
    /// Shows <paramref name="rows" /> (every row of the list, in order) through the search, keeping the selected rows
    /// that are still shown selected.
    /// </summary>
    public void SetRows(IReadOnlyList<ModRowViewModel> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _given = rows;
        _all = _ordering is { } ordering ? ordering(rows) : rows;
        Refill();
    }

    /// <summary>
    /// Puts the rows in the order <paramref name="ordering" /> returns from now on, instead of the order
    /// <see cref="SetRows" /> gets them in, and shows them so at once. <see langword="null" /> goes back to that order.
    /// </summary>
    public void SetOrdering(Func<IReadOnlyList<ModRowViewModel>, IReadOnlyList<ModRowViewModel>>? ordering)
    {
        _ordering = ordering;
        SetRows(_given);
    }

    /// <summary>
    /// Selects exactly <paramref name="rows" /> (those that are shown).
    /// </summary>
    public void Select(IEnumerable<ModRowViewModel> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        SelectedRows.Clear();
        foreach (var row in rows.Where(Rows.Contains))
        {
            SelectedRows.Add(row);
        }
    }

    // Whether the row matches the search text: its title, UniqueModName or source (which holds the Workshop ID)
    // contains it, ignoring case.
    private bool MatchesSearch(ModRowViewModel row)
    {
        var text = SearchText?.Trim() ?? string.Empty;
        return text.Length == 0
            || row.Title.Contains(text, StringComparison.CurrentCultureIgnoreCase)
            || row.UniqueModName.Contains(text, StringComparison.CurrentCultureIgnoreCase)
            || row.Source.Contains(text, StringComparison.CurrentCultureIgnoreCase);
    }

    partial void OnSearchTextChanged(string value) => Refill();

    private void OnSelectedRowsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        NotifySelection();
        if (!_refilling)
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // Tells the view that the selected rows' statuses may have changed.
    private void NotifySelection()
    {
        OnPropertyChanged(nameof(HasMultiSelection));
        OnPropertyChanged(nameof(SelectionText));
        OnPropertyChanged(nameof(SyncableCount));
        OnPropertyChanged(nameof(SyncText));
        OnPropertyChanged(nameof(RemoveText));
    }

    // Changes the shown rows with as few moves as possible, then puts back the selection the list view may have dropped.
    private void Refill()
    {
        _refilling = true;
        try
        {
            var selected = SelectedRows.ToList();
            var wanted = _all.Where(MatchesSearch).ToList();
            var isWanted = wanted.ToHashSet();
            for (var index = Rows.Count - 1; index >= 0; index--)
            {
                if (!isWanted.Contains(Rows[index]))
                {
                    Rows.RemoveAt(index);
                }
            }

            for (var index = 0; index < wanted.Count; index++)
            {
                var current = Rows.IndexOf(wanted[index]);
                if (current < 0)
                {
                    Rows.Insert(index, wanted[index]);
                }
                else if (current != index)
                {
                    Rows.Move(current, index);
                }
            }

            foreach (var row in selected.Where(row => !isWanted.Contains(row)))
            {
                SelectedRows.Remove(row);
            }

            foreach (var row in selected.Where(row => isWanted.Contains(row) && !SelectedRows.Contains(row)))
            {
                SelectedRows.Add(row);
            }
        }
        finally
        {
            _refilling = false;
        }

        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(EmptyText));
        NotifySelection();
    }
}