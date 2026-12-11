using System.Collections.Concurrent;
using System.Collections.Specialized;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Library.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.Authors.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Exceptions;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// The sort menu above the Inactive list (issue #177; spec "Library view"): by name, author, installed date or Workshop
/// update date, each either way. The choice is kept as <c>inactiveSort</c> in <c>settings.json</c> and applies at the
/// next start; a file that can't be read or written keeps the default or the chosen order for this run. Sorting by
/// author looks up the authors of the inactive mods (Workshop authors through Steam, a few at a time, kept for the run)
/// and sorts again once they are known. A singleton that lives as long as the main window's library, so its event
/// subscriptions need no unsubscribing.
/// </summary>
public sealed partial class InactiveSortViewModel : ObservableObject, IInactiveListSort
{
    // How many authors are looked up at the same time.
    private const int AuthorLookups = 4;

    private readonly LibraryViewModel _library;
    private readonly ISettingsStore _settings;
    private readonly IModRowOrdering _ordering;
    private readonly IModAuthorResolver _authorResolver;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<InactiveSortViewModel> _logger;

    // Known authors' names by mod folder, and the folders already asked about this run (known or not).
    private readonly Dictionary<string, string> _authors = new(StringComparer.Ordinal);
    private readonly HashSet<string> _askedAuthors = new(StringComparer.Ordinal);
    private bool _authorLookupQueued;
    private bool _started;

    public InactiveSortViewModel(
        LibraryViewModel library,
        ISettingsStore settings,
        IModRowOrdering ordering,
        IModAuthorResolver authorResolver,
        IUiDispatcher dispatcher,
        ILogger<InactiveSortViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(ordering);
        ArgumentNullException.ThrowIfNull(authorResolver);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(logger);
        _library = library;
        _settings = settings;
        _ordering = ordering;
        _authorResolver = authorResolver;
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
        try
        {
            var saved = (await _settings.LoadAsync(cancellationToken)).InactiveSort;
            Order = new ModSortOrder(saved?.Key ?? ModSortOrder.Default.Key, saved?.Direction ?? ModSortOrder.Default.Direction);
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't read the saved order of the Inactive list; sorting by name");
        }

        ShowOrder();
        _library.Inactive.Sort = this;
        _library.Inactive.SetOrdering(Sort);
        _library.Inactive.Rows.CollectionChanged += OnInactiveRowsChanged;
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
        _library.Inactive.SetOrdering(Sort);
        QueueAuthorLookup();
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Sorted the Inactive list by {SortKey}, {SortDirection}", order.Key, order.Direction);
        }

        try
        {
            await _settings.UpdateAsync(file => file with { InactiveSort = new InactiveListSort { Key = order.Key, Direction = order.Direction } });
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't save the order of the Inactive list");
        }
    }

    private IReadOnlyList<ModRowViewModel> Sort(IReadOnlyList<ModRowViewModel> rows) =>
        _ordering.Sort(rows, Order, _authors);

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
    private async void StartAuthorLookup()
    {
        _authorLookupQueued = false;
        try
        {
            await LookUpAuthorsAsync();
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

        var mods = _library.Inactive.Rows
            .Select(row => row.Mod)
            .Where(mod => _askedAuthors.Add(mod.Folder))
            .ToList();
        if (mods.Count == 0)
        {
            return;
        }

        IsLookingUpAuthors = true;
        var found = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        try
        {
            await Parallel.ForEachAsync(
                mods,
                new ParallelOptions { MaxDegreeOfParallelism = AuthorLookups },
                async (mod, cancellationToken) =>
                {
                    if (await _authorResolver.ResolveAsync(mod, cancellationToken) is { Name: { } name } && !string.IsNullOrWhiteSpace(name))
                    {
                        found[mod.Folder] = name.Trim();
                    }
                });
        }
        finally
        {
            foreach (var (folder, name) in found)
            {
                _authors[folder] = name;
            }

            IsLookingUpAuthors = false;
        }

        if (Order.Key == ModSortKey.Author)
        {
            _library.Inactive.SetOrdering(Sort);
        }

        // Rows that arrived while the lookup ran.
        QueueAuthorLookup();
    }
}