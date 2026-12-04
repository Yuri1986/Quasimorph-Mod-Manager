using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// The Inactive or the Active list of the main window: its rows, the live search over them (title, UniqueModName,
/// source with the Workshop ID) and the selected rows. The library view model fills it with every row in list order and
/// acts on the selection.
/// </summary>
public sealed partial class ModListViewModel : ObservableObject
{
    private IReadOnlyList<ModRowViewModel> _all = [];
    private bool _refilling;

    /// <param name="automationPrefix">"Library.Inactive" or "Library.Active".</param>
    /// <param name="emptyText">What the list says when it has no rows at all.</param>
    public ModListViewModel(string automationPrefix, string emptyText)
    {
        AutomationPrefix = automationPrefix;
        EmptyText = emptyText;
        ClearSearchCommand = new RelayCommand(() => SearchText = string.Empty);
        SelectedRows.CollectionChanged += OnSelectedRowsChanged;
    }

    /// <summary>
    /// Raised when the user changes the selection (not when a refill restores it).
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    /// The list's AutomationId prefix: "Library.Inactive" or "Library.Active".
    /// </summary>
    public string AutomationPrefix { get; }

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
        _all = rows;
        Refill();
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

    /// <summary>
    /// Whether <paramref name="row" /> matches <paramref name="search" />: its title, UniqueModName or source (which
    /// holds the Workshop ID) contains it, ignoring case.
    /// </summary>
    public static bool Matches(ModRowViewModel row, string search)
    {
        ArgumentNullException.ThrowIfNull(row);
        var text = search?.Trim() ?? string.Empty;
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

    /// <summary>
    /// Tells the view that the selected rows' statuses may have changed.
    /// </summary>
    public void NotifySelection()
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
            var wanted = _all.Where(row => Matches(row, SearchText)).ToList();
            for (var index = Rows.Count - 1; index >= 0; index--)
            {
                if (!wanted.Contains(Rows[index]))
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

            foreach (var row in selected.Where(row => !wanted.Contains(row)))
            {
                SelectedRows.Remove(row);
            }

            foreach (var row in selected.Where(row => wanted.Contains(row) && !SelectedRows.Contains(row)))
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