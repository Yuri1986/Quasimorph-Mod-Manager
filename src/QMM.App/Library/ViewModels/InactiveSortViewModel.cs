using System.Collections.Specialized;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Library.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// The sort menu above the Inactive list (issue #177; spec "Library view"): by name, author, installed date or Workshop
/// update date, each either way. The choice is kept through <see cref="IInactiveSortSettings" /> and applies at the
/// next start; a file that can't be read or written keeps the default or the chosen order for this run. Sorting by
/// author looks up the authors of the inactive mods through <see cref="IModAuthorSortNames" /> (Workshop authors
/// through Steam, together, kept for the run) and sorts again once they are known. It sorts the list the composition
/// root gives it (<see cref="ISortableModList" />: the Inactive list). A singleton that lives as long as the main
/// window's library, so its event subscriptions need no unsubscribing.
/// </summary>
public sealed partial class InactiveSortViewModel : ObservableObject, IInactiveListSort
{
    private readonly ISortableModList _list;
    private readonly IInactiveSortSettings _sortSettings;
    private readonly IModRowOrdering _ordering;
    private readonly IModAuthorSortNames _authors;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<InactiveSortViewModel> _logger;
    private bool _authorLookupQueued;
    private bool _started;

    public InactiveSortViewModel(
        ISortableModList list,
        IInactiveSortSettings sortSettings,
        IModRowOrdering ordering,
        IModAuthorSortNames authors,
        IUiDispatcher dispatcher,
        ILogger<InactiveSortViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(sortSettings);
        ArgumentNullException.ThrowIfNull(ordering);
        ArgumentNullException.ThrowIfNull(authors);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(logger);
        _list = list;
        _sortSettings = sortSettings;
        _ordering = ordering;
        _authors = authors;
        _dispatcher = dispatcher;
        _logger = logger;

        var choose = new AsyncRelayCommand<InactiveSortOptionViewModel>(option => option is null ? Task.CompletedTask : ChooseAsync(option.Order));
        Options =
        [
            new(new(ModSortKey.Name, SortDirection.Ascending), "Name, A to Z", choose),
            new(new(ModSortKey.Name, SortDirection.Descending), "Name, Z to A", choose),
            new(new(ModSortKey.Author, SortDirection.Ascending), "Author, A to Z", choose),
            new(new(ModSortKey.Author, SortDirection.Descending), "Author, Z to A", choose),
            new(new(ModSortKey.Installed, SortDirection.Descending), "Installed, newest first", choose),
            new(new(ModSortKey.Installed, SortDirection.Ascending), "Installed, oldest first", choose),
            new(new(ModSortKey.Updated, SortDirection.Descending), "Updated, newest first", choose),
            new(new(ModSortKey.Updated, SortDirection.Ascending), "Updated, oldest first", choose),
        ];
        ShowOrder();
    }

    /// <summary>
    /// The menu's entries, the current one checked.
    /// </summary>
    public IReadOnlyList<InactiveSortOptionViewModel> Options { get; }

    /// <summary>
    /// The order the Inactive list is sorted in.
    /// </summary>
    public ModSortOrder Order { get; private set; } = ModSortOrder.Default;

    /// <summary>
    /// The sort button's text: the current entry, and "looking up authors…" while authors are looked up.
    /// </summary>
    public string Label => IsLookingUpAuthors ? $"{Current.Label} (looking up authors…)" : Current.Label;

    /// <summary>
    /// Whether authors are being looked up for sorting by author.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label))]
    public partial bool IsLookingUpAuthors { get; private set; }

    private InactiveSortOptionViewModel Current => Options.First(option => option.Order == Order);

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_started)
        {
            return;
        }

        _started = true;
        ModSortOrder? saved;
        try
        {
            // Null when settings.json can't be read (logged): the order stays as it is.
            saved = await _sortSettings.LoadAsync(cancellationToken);
        }
        catch
        {
            // Cancelled, or a fault passed on to the caller: nothing is attached yet, so a later start may try again.
            _started = false;
            throw;
        }

        if (saved is not null)
        {
            Order = saved;
        }

        ShowOrder();
        _list.Sort = this;
        _list.SetOrdering(Sort);
        _list.Rows.CollectionChanged += OnInactiveRowsChanged;
        QueueAuthorLookup();
    }

    /// <summary>
    /// Sorts the Inactive list in <paramref name="order" /> and saves the choice.
    /// </summary>
    public async Task ChooseAsync(ModSortOrder order)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (order == Order)
        {
            return;
        }

        Order = order;
        ShowOrder();
        _list.SetOrdering(Sort);
        _authors.ForgetFailures();
        QueueAuthorLookup();
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Sorted the Inactive list by {SortKey}, {SortDirection}", order.Key, order.Direction);
        }

        await _sortSettings.SaveAsync(order);
    }

    private IReadOnlyList<ModRowViewModel> Sort(IReadOnlyList<ModRowViewModel> rows) =>
        _ordering.Sort(rows, Order, _authors.Names);

    private void ShowOrder()
    {
        foreach (var option in Options)
        {
            option.IsChecked = option.Order == Order;
        }

        OnPropertyChanged(nameof(Order));
        OnPropertyChanged(nameof(Label));
    }

    // A scan or an edit changed the Inactive list: new mods there may need their authors.
    private void OnInactiveRowsChanged(object? sender, NotifyCollectionChangedEventArgs e) => QueueAuthorLookup();

    // Looks up the authors once the current changes are done (a scan changes the rows one by one).
    private void QueueAuthorLookup()
    {
        if (Order.Key != ModSortKey.Author || _authorLookupQueued)
        {
            return;
        }

        _authorLookupQueued = true;
        _dispatcher.Post(StartAuthorLookup);
    }

    // An event-driven start can't pass an exception on, so one that LookUpAuthorsAsync doesn't handle is logged here.
    // A cancellation isn't turned into an error: the lookup passes no token, so the resolver never cancels it (its
    // contract), and one that came anyway is logged at Debug.
    private async void StartAuthorLookup()
    {
        _authorLookupQueued = false;
        try
        {
            await LookUpAuthorsAsync();
        }
        catch (OperationCanceledException exception)
        {
            // Swallowed on purpose (review AF-D9): top-level handler, no caller to pass it to. Letting it escape the
            // async void method would reach the dispatcher's unhandled-exception handler and be logged as Critical.
            _logger.LogDebug(exception, "The author lookup of the inactive mods was cancelled");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Couldn't look up the authors of the inactive mods");
        }
    }

    private async Task LookUpAuthorsAsync()
    {
        if (Order.Key != ModSortKey.Author || IsLookingUpAuthors)
        {
            return;
        }

        // Mods not asked about yet, with the failed ones; none when only failed ones are left.
        var mods = _authors.TakeLookups(_list.Rows.Select(row => row.Mod));
        if (mods.Count == 0)
        {
            return;
        }

        IsLookingUpAuthors = true;
        try
        {
            await _authors.LookUpAsync(mods);
        }
        finally
        {
            IsLookingUpAuthors = false;
        }

        if (Order.Key == ModSortKey.Author)
        {
            _list.SetOrdering(Sort);
        }

        // Rows that arrived while the lookup ran.
        QueueAuthorLookup();
    }
}