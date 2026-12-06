using System.Collections.ObjectModel;
using System.Globalization;

using Avalonia.Media.Imaging;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Removal.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Abstractions;
using QMM.Core.LoadFailures.Models;
using QMM.Core.LoadOrder.Abstractions;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Time.Abstractions;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// The main window's library: the installed mods split into the Inactive and the Active list, the details panel of the
/// selected mod, and the staged load order that Save writes to <c>modprefs.json</c> and Restore drops. Filled by a scan
/// at startup and by Refresh. Register it as a singleton (shared state, and it owns the selected mod's thumbnail).
/// </summary>
public sealed partial class LibraryViewModel : ObservableObject, IModRowActions, IDisposable
{
    private const string NoModsText = "No mods installed yet. Use Add mod or Workshop to get some.";
    private const string AllActiveText = "Every installed mod is active.";

    // The details panel shows the thumbnail with UniformToFill in a 172-pixel-high box as wide as the panel (at least
    // 260 pixels, about 345 in the default 1280-pixel window, minus 32 of margins). UniformToFill scales a square or
    // landscape image to the box's width, so decoding at 480 pixels keeps it sharp at the usual widths and at 125-150 %
    // display scaling, without decoding a large Workshop preview at full size.
    private const int ThumbnailWidth = 480;

    private readonly ILibraryLoader _loader;
    private readonly IModStatusResolver _statusResolver;
    private readonly IModProblemDetector _problemDetector;
    private readonly ILoadOrderService _loadOrderService;
    private readonly ILoadOrderStaging _staging;
    private readonly ILoadOrderSorter _sorter;
    private readonly IStagedLoadOrder _stagedOrder;
    private readonly IPlayerLogReader _playerLog;
    private readonly IShellLauncher _shell;
    private readonly IModDisplayFormatter _formatter;
    private readonly IThumbnailLoader _thumbnails;
    private readonly IOperationGuard _guard;
    private readonly IOperationPreflight _preflight;
    private readonly IOperationTracker _tracker;
    private readonly IModRemovalWorkflow _removal;
    private readonly IDialogService _dialogs;
    private readonly IModUpdateStatusCache _updateStatuses;
    private readonly ILibraryRefreshRequests _refreshRequests;
    private readonly ModUpdatesViewModel _updates;
    private readonly IModPageLinks _pageLinks;
    private readonly IPageOpener _pages;
    private readonly IFolderOpener _folders;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<LibraryViewModel> _logger;
    private readonly DateTimeOffset _sessionStart;
    private readonly HashSet<string> _seenFolders = new(StringComparer.Ordinal);
    private IReadOnlyList<ModProblem> _scanProblems = [];
    private PlayerLogReport? _loadFailures;
    private bool _syncingSelection;
    private bool _rebuildingRows;
    private TaskCompletionSource? _pendingScan;
    private CancellationTokenSource? _thumbnailLoad;
    private string? _thumbnailFolder;

    public LibraryViewModel(
        ILibraryLoader loader,
        IModStatusResolver statusResolver,
        IModProblemDetector problemDetector,
        ILoadOrderService loadOrderService,
        ILoadOrderStaging staging,
        ILoadOrderSorter sorter,
        IStagedLoadOrder stagedOrder,
        IPlayerLogReader playerLog,
        IModDisplayFormatter formatter,
        IThumbnailLoader thumbnails,
        IOperationGuard guard,
        IOperationPreflight preflight,
        IOperationTracker tracker,
        IModRemovalWorkflow removal,
        IDialogService dialogs,
        IModUpdateStatusCache updateStatuses,
        ILibraryRefreshRequests refreshRequests,
        ModUpdatesViewModel updates,
        IModPageLinks pageLinks,
        IPageOpener pages,
        IFolderOpener folders,
        IShellLauncher shell,
        IClock clock,
        IUiDispatcher dispatcher,
        ILogger<LibraryViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(clock);
        _loader = loader;
        _statusResolver = statusResolver;
        _problemDetector = problemDetector;
        _loadOrderService = loadOrderService;
        _staging = staging;
        _sorter = sorter;
        _stagedOrder = stagedOrder;
        _playerLog = playerLog;
        _formatter = formatter;
        _thumbnails = thumbnails;
        _guard = guard;
        _preflight = preflight;
        _tracker = tracker;
        _removal = removal;
        _dialogs = dialogs;
        _updateStatuses = updateStatuses;
        _refreshRequests = refreshRequests;
        _updates = updates;
        _pageLinks = pageLinks;
        _pages = pages;
        _folders = folders;
        _shell = shell;
        _dispatcher = dispatcher;
        _logger = logger;
        _sessionStart = clock.UtcNow;

        Inactive = new ModListViewModel(NoModsText);
        Active = new ModListViewModel("No mod is active. Select mods on the left and press ».");
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsScanning);
        SaveCommand = new AsyncRelayCommand(SaveChangesAsync, () => HasChanges);
        RestoreCommand = new RelayCommand(_stagedOrder.Restore, () => HasChanges);
        ActivateCommand = new AsyncRelayCommand(ActivateSelectedAsync);
        DeactivateCommand = new AsyncRelayCommand(DeactivateSelectedAsync);
        MoveUpCommand = new AsyncRelayCommand(() => SelectedMod is { } row ? MoveUpAsync(row) : Task.CompletedTask);
        MoveDownCommand = new AsyncRelayCommand(() => SelectedMod is { } row ? MoveDownAsync(row) : Task.CompletedTask);
        AutoSortCommand = new AsyncRelayCommand(AutoSortAsync);
        CleanUpCommand = new AsyncRelayCommand(CleanUpAsync);
        CheckLoadFailuresCommand = new AsyncRelayCommand(CheckLoadFailuresAsync);
        SyncInactiveCommand = new AsyncRelayCommand(() => SyncAsync(Inactive), () => Inactive.SyncableCount > 0);
        SyncActiveCommand = new AsyncRelayCommand(() => SyncAsync(Active), () => Active.SyncableCount > 0);
        RemoveInactiveCommand = new AsyncRelayCommand(
            () => RemoveRowsAsync(Inactive.SelectedInListOrder()),
            () => Inactive.SelectedRows.Count > 0);
        RemoveActiveCommand = new AsyncRelayCommand(
            () => RemoveRowsAsync(Active.SelectedInListOrder()),
            () => Active.SelectedRows.Count > 0);
        RemoveSelectedCommand = new AsyncRelayCommand(RemoveSelectedAsync, () => HasSelectedMod);
        OpenFolderCommand = new AsyncRelayCommand(OpenFolderAsync);
        OpenWebPageCommand = new AsyncRelayCommand(OpenWebPageAsync);
        OpenSteamPageCommand = new AsyncRelayCommand(OpenSteamPageAsync);
        KeepThisCopyCommand = new AsyncRelayCommand(KeepThisCopyAsync);

        Inactive.SelectionChanged += OnInactiveSelectionChanged;
        Active.SelectionChanged += OnActiveSelectionChanged;
        _stagedOrder.Changed += OnStagedOrderChanged;
        _updateStatuses.Changed += OnUpdateStatusesChanged;
        _refreshRequests.Requested += OnRefreshRequested;
    }

    /// <summary>
    /// The installed mods the staged load order doesn't load, in scan order (mods without a manifest last).
    /// </summary>
    public ModListViewModel Inactive { get; }

    /// <summary>
    /// The mods the staged load order loads, in load order.
    /// </summary>
    public ModListViewModel Active { get; }

    /// <summary>
    /// Every row, in scan order.
    /// </summary>
    public ObservableCollection<ModRowViewModel> Mods { get; } = [];

    /// <summary>
    /// The mod shown in the details panel: the row selected last, in either list.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HasSelectedMod),
        nameof(HasWebPage),
        nameof(HasSteamPage),
        nameof(HasDirectWebPage))]
    public partial ModRowViewModel? SelectedMod { get; set; }

    /// <summary>
    /// The selected mod's preview image, loaded off the UI thread after the selection changes; <see langword="null" />
    /// while it loads and when there is none. The library owns (and disposes) it.
    /// </summary>
    [ObservableProperty]
    public partial Bitmap? SelectedThumbnail { get; private set; }

    /// <summary>
    /// Whether the selected mod has a preview image to show: it has a <c>thumbnail.png</c> that could be read (or is
    /// still loading), so the "No preview image" placeholder doesn't flash while it loads.
    /// </summary>
    [ObservableProperty]
    public partial bool HasSelectedThumbnail { get; private set; }

    /// <summary>
    /// The load of the selected mod's thumbnail; completes once it is shown or dropped. For tests.
    /// </summary>
    public Task ThumbnailLoading { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Whether the details panel shows a mod.
    /// </summary>
    public bool HasSelectedMod => SelectedMod is not null;

    /// <summary>
    /// Whether "Source page" applies: Workshop and GitHub mods.
    /// </summary>
    public bool HasWebPage => SelectedMod is { } row && _pageLinks.WebPage(row.Mod.Source) is not null;

    /// <summary>
    /// Whether "Source page" opens the web page directly: GitHub mods.
    /// </summary>
    public bool HasDirectWebPage => HasWebPage && !HasSteamPage;

    /// <summary>
    /// Whether "Source page" offers "Open in Steam": Workshop mods.
    /// </summary>
    public bool HasSteamPage => SelectedMod is { } row && _pageLinks.SteamClientPage(row.Mod.Source) is not null;

    /// <summary>
    /// Whether a scan is running.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    public partial bool IsScanning { get; private set; }

    /// <summary>
    /// Whether the staged load order differs from <c>modprefs.json</c>.
    /// </summary>
    public bool HasChanges => _stagedOrder.HasChanges;

    /// <summary>
    /// The number of changed mods.
    /// </summary>
    public int ChangeCount => _stagedOrder.ChangeCount;

    /// <summary>
    /// The Save button's label: "Save (3)" with changes, "Saved" without.
    /// </summary>
    public string SaveText => HasChanges
        ? string.Create(CultureInfo.CurrentCulture, $"Save ({ChangeCount})")
        : "Saved";

    /// <summary>
    /// The Inactive list's header note: "4 installed, not loaded".
    /// </summary>
    public string InactiveSummary => string.Create(CultureInfo.CurrentCulture, $"{Inactive.TotalCount} installed, not loaded");

    /// <summary>
    /// The Active list's header note: "5 loaded, in load order".
    /// </summary>
    public string ActiveSummary => string.Create(CultureInfo.CurrentCulture, $"{Active.TotalCount} loaded, in load order");

    /// <summary>
    /// The number of mods with a warning.
    /// </summary>
    public int WarningCount => Mods.Count(row => row.HasWarning);

    /// <summary>
    /// The footer under the Active list: "2 warnings".
    /// </summary>
    public string WarningSummary => WarningCount switch
    {
        0 => "No warnings",
        1 => "1 warning",
        _ => string.Create(CultureInfo.CurrentCulture, $"{WarningCount} warnings"),
    };

    /// <summary>
    /// Whether any mod has a warning, which colours the footer.
    /// </summary>
    public bool HasWarnings => WarningCount > 0;

    /// <summary>
    /// The number of mods with a newer version (the Updates button's badge).
    /// </summary>
    public int UpdateCount => Mods.Count(row => row.CanUpdate);

    /// <summary>
    /// Whether any mod has a newer version.
    /// </summary>
    public bool HasUpdates => UpdateCount > 0;

    /// <summary>
    /// Whether no mod was found.
    /// </summary>
    public bool HasNoMods => Mods.Count == 0;

    /// <summary>
    /// Refresh: scans again, through the operation guard (the Scan operation). Staged edits are kept.
    /// </summary>
    public IAsyncRelayCommand RefreshCommand { get; }

    /// <summary>
    /// Save: writes the staged load order (the Enable/disable and Reorder operations).
    /// </summary>
    public IAsyncRelayCommand SaveCommand { get; }

    /// <summary>
    /// Restore: drops the staged edits.
    /// </summary>
    public IRelayCommand RestoreCommand { get; }

    /// <summary>
    /// »: activates the selected inactive mods, at the end of the load order (staged).
    /// </summary>
    public IAsyncRelayCommand ActivateCommand { get; }

    /// <summary>
    /// «: deactivates the selected active mods (staged).
    /// </summary>
    public IAsyncRelayCommand DeactivateCommand { get; }

    /// <summary>
    /// ↑ and Alt+Up: moves the selected active mod up (staged).
    /// </summary>
    public IAsyncRelayCommand MoveUpCommand { get; }

    /// <summary>
    /// ↓ and Alt+Down: moves the selected active mod down (staged).
    /// </summary>
    public IAsyncRelayCommand MoveDownCommand { get; }

    /// <summary>
    /// Auto-sort: puts every active mod after its dependencies (staged).
    /// </summary>
    public IAsyncRelayCommand AutoSortCommand { get; }

    /// <summary>
    /// Clean up mod list: removes the entries for mods that aren't installed (the Clean up operation; written at once).
    /// </summary>
    public IAsyncRelayCommand CleanUpCommand { get; }

    /// <summary>
    /// Check Player.log: reads the load failures of the last game start (the load-failure panel operation).
    /// </summary>
    public IAsyncRelayCommand CheckLoadFailuresCommand { get; }

    /// <summary>
    /// The Inactive selection bar's Sync: reinstalls the selected unknown-baseline mods.
    /// </summary>
    public IAsyncRelayCommand SyncInactiveCommand { get; }

    /// <summary>
    /// The Active selection bar's Sync.
    /// </summary>
    public IAsyncRelayCommand SyncActiveCommand { get; }

    /// <summary>
    /// The Inactive selection bar's Remove: removes every selected inactive mod after one confirmation.
    /// </summary>
    public IAsyncRelayCommand RemoveInactiveCommand { get; }

    /// <summary>
    /// The Active selection bar's Remove.
    /// </summary>
    public IAsyncRelayCommand RemoveActiveCommand { get; }

    /// <summary>
    /// The details panel's Remove and the Delete key: removes the selected mods of the list the selection is in.
    /// </summary>
    public IAsyncRelayCommand RemoveSelectedCommand { get; }

    /// <summary>
    /// The details panel's "Open folder".
    /// </summary>
    public IAsyncRelayCommand OpenFolderCommand { get; }

    /// <summary>
    /// "Source page" (GitHub) or its "Open in browser" item (Workshop).
    /// </summary>
    public IAsyncRelayCommand OpenWebPageCommand { get; }

    /// <summary>
    /// "Source page" → "Open in Steam" (Workshop).
    /// </summary>
    public IAsyncRelayCommand OpenSteamPageCommand { get; }

    /// <summary>
    /// The duplicate warning's "Keep this copy": removes the other copies of the selected mod.
    /// </summary>
    public IAsyncRelayCommand KeepThisCopyCommand { get; }

    /// <summary>
    /// The startup scan. Skipped silently when the Scan operation's settings are invalid, because the setup banner
    /// already says why. Call it on the UI thread.
    /// </summary>
    public async Task LoadOnStartupAsync(CancellationToken cancellationToken = default)
    {
        var check = await _preflight.CheckAsync(Operation.Scan, cancellationToken);
        if (!check.CanStart)
        {
            _logger.LogInformation("Skipped the startup scan: the mods folder settings are invalid");
            return;
        }

        await ScanAsync(cancellationToken);
    }

    /// <summary>
    /// Raised after Save wrote the staged load order to <c>modprefs.json</c>.
    /// </summary>
    public event EventHandler? LoadOrderSaved;

    /// <summary>
    /// The mods of the last scan, in scan order.
    /// </summary>
    public IReadOnlyList<InstalledMod> InstalledMods { get; private set; } = [];

    /// <summary>
    /// Whether the load order is known (modprefs.json was read at the last scan).
    /// </summary>
    public bool IsLoadOrderKnown => _stagedOrder.Staged is not null;

    /// <summary>
    /// The UniqueModNames of the Active list, in load order (staged).
    /// </summary>
    public IReadOnlyList<string> ActiveNames => _stagedOrder.ActiveNames;

    /// <summary>
    /// Stages exactly <paramref name="activeOrder" /> as the Active list (loading a named mod list); installed mods it
    /// doesn't name become inactive. Returns whether it was staged (the load order must be known; see the guard).
    /// </summary>
    public async Task<bool> StageActiveOrderAsync(IReadOnlyList<string> activeOrder)
    {
        ArgumentNullException.ThrowIfNull(activeOrder);
        if (!await EnsureLoadOrderKnownAsync())
        {
            return false;
        }

        _stagedOrder.Edit(order => _staging.ApplyActive(order, _stagedOrder.Installed, activeOrder));
        return true;
    }

    /// <summary>
    /// Drag and drop in the Active list: moves <paramref name="row" /> to the place of <paramref name="target" />
    /// (staged).
    /// </summary>
    public Task MoveAsync(ModRowViewModel row, ModRowViewModel target)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(target);

        if (row.Mod.UniqueModName is { } name && target.Mod.UniqueModName is { } anchor && row.IsActive && target.IsActive)
        {
            _stagedOrder.Edit(order => _staging.MoveTo(order, _stagedOrder.Installed, name, anchor));
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Saves the staged load order when there are changes. Returns whether nothing is left unsaved.
    /// </summary>
    public async Task<bool> SaveChangesAsync()
    {
        if (!HasChanges)
        {
            return true;
        }

        if (await _guard.EnsureAsync(Operation.EnableDisable) != GuardDecision.Proceed
            || _stagedOrder.ToSave() is not { } toSave)
        {
            return false;
        }

        try
        {
            using (_tracker.Begin("Saving the load order"))
            {
                if (await _loadOrderService.SaveAsync(toSave) is not { } written)
                {
                    await _dialogs.ShowErrorAsync(
                        "Can't save the load order",
                        "The game data folder isn't set, so modprefs.json can't be written.",
                        ["Close"]);
                    return false;
                }

                _stagedOrder.MarkSaved(written);
                LoadOrderSaved?.Invoke(this, EventArgs.Empty);
                return true;
            }
        }
        catch (Exception exception) when (exception is ModPrefsUnreadableException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Saving the load order failed");
            await _dialogs.ShowErrorAsync("Can't save the load order", exception.Message, ["Close"]);
            return false;
        }
    }

    /// <inheritdoc />
    public async Task ToggleActiveAsync(ModRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (row.Mod.UniqueModName is not { } name || !await EnsureLoadOrderKnownAsync())
        {
            return;
        }

        if (row.IsActive)
        {
            _stagedOrder.Edit(order => _staging.Deactivate(order, [name]));
            Inactive.Select([row]);
        }
        else
        {
            _stagedOrder.Edit(order => _staging.Activate(order, _stagedOrder.Installed, [name]));
            Active.Select([row]);
        }

        SelectedMod = row;
    }

    /// <inheritdoc />
    public Task UpdateAsync(ModRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return _updates.UpdateAsync(row.Mod);
    }

    /// <inheritdoc />
    public Task SyncAsync(ModRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return _updates.SyncAsync(row.Mod);
    }

    /// <inheritdoc />
    public Task MoveUpAsync(ModRowViewModel row) => MoveByAsync(row, -1);

    /// <inheritdoc />
    public Task MoveDownAsync(ModRowViewModel row) => MoveByAsync(row, 1);

    /// <inheritdoc />
    public async Task RemoveAsync(ModRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        // The removal workflow guards, confirms and reports; a removed folder needs a fresh scan.
        if (await _removal.RemoveAsync(row.Mod))
        {
            await ScanAsync(CancellationToken.None);
        }
    }

    /// <summary>
    /// Releases the selected mod's thumbnail and stops listening.
    /// </summary>
    public void Dispose()
    {
        Inactive.SelectionChanged -= OnInactiveSelectionChanged;
        Active.SelectionChanged -= OnActiveSelectionChanged;
        _stagedOrder.Changed -= OnStagedOrderChanged;
        _updateStatuses.Changed -= OnUpdateStatusesChanged;
        _refreshRequests.Requested -= OnRefreshRequested;
        ClearMods();
        ShowThumbnail(null);
    }

    partial void OnSelectedModChanged(ModRowViewModel? value)
    {
        RemoveSelectedCommand.NotifyCanExecuteChanged();
        if (value is not null)
        {
            _seenFolders.Add(value.Folder);
            value.IsNew = false;
        }

        // A rescan replaces the rows; Show puts the thumbnail of the re-selected row back once it is done.
        if (!_rebuildingRows)
        {
            ShowThumbnail(value);
        }
    }

    // Shows the thumbnail of row: the bitmap of the same folder stays until the new one arrives (a rescan reloads it
    // without a blank frame); any other bitmap goes at once. The load of the previous selection is cancelled, and a
    // bitmap that arrives after the selection moved on is disposed.
    private void ShowThumbnail(ModRowViewModel? row)
    {
        // Cleared first: a cancelled load checks this field to see that it is no longer the current one.
        var previousLoad = _thumbnailLoad;
        _thumbnailLoad = null;
        previousLoad?.Cancel();
        var path = row?.Mod.ThumbnailPath;
        if (path is null || row!.Folder != _thumbnailFolder)
        {
            ReplaceThumbnail(null);
            HasSelectedThumbnail = path is not null;
        }

        _thumbnailFolder = path is null ? null : row!.Folder;
        if (path is null)
        {
            ThumbnailLoading = Task.CompletedTask;
            return;
        }

        var load = new CancellationTokenSource();
        _thumbnailLoad = load;
        ThumbnailLoading = LoadThumbnailAsync(path, load);
    }

    private async Task LoadThumbnailAsync(string path, CancellationTokenSource load)
    {
        try
        {
            var bitmap = await _thumbnails.LoadAsync(path, ThumbnailWidth, load.Token);
            if (load != _thumbnailLoad)
            {
                // The selection moved on while the image was decoded.
                bitmap?.Dispose();
                return;
            }

            ReplaceThumbnail(bitmap);
            HasSelectedThumbnail = bitmap is not null;
        }
        catch (OperationCanceledException)
        {
            // The selection moved on before the image was decoded.
        }
        catch (Exception exception)
        {
            // The loader reports unreadable files itself; anything else must not leave a blank box.
            _logger.LogWarning(exception, "Couldn't show the preview image {ThumbnailPath}", path);
            if (load == _thumbnailLoad)
            {
                HasSelectedThumbnail = false;
            }
        }
        finally
        {
            if (_thumbnailLoad == load)
            {
                _thumbnailLoad = null;
            }

            load.Dispose();
        }
    }

    private void ReplaceThumbnail(Bitmap? bitmap)
    {
        var previous = SelectedThumbnail;
        SelectedThumbnail = bitmap;
        previous?.Dispose();
    }

    // Selecting in one list clears the other, so the column buttons and Delete act on one list.
    private void OnInactiveSelectionChanged(object? sender, EventArgs e) => OnListSelectionChanged(Inactive, Active);

    private void OnActiveSelectionChanged(object? sender, EventArgs e) => OnListSelectionChanged(Active, Inactive);

    private void OnListSelectionChanged(ModListViewModel list, ModListViewModel other)
    {
        NotifySelectionCommands();
        if (_syncingSelection || list.SelectedRows.Count == 0)
        {
            return;
        }

        _syncingSelection = true;
        try
        {
            other.SelectedRows.Clear();
            SelectedMod = list.SelectedRows[^1];
        }
        finally
        {
            _syncingSelection = false;
        }
    }

    private void NotifySelectionCommands()
    {
        SyncInactiveCommand.NotifyCanExecuteChanged();
        SyncActiveCommand.NotifyCanExecuteChanged();
        RemoveInactiveCommand.NotifyCanExecuteChanged();
        RemoveActiveCommand.NotifyCanExecuteChanged();
    }

    private void OnStagedOrderChanged(object? sender, EventArgs e)
    {
        ShowStagedOrder();
        OnPropertyChanged(nameof(HasChanges));
        OnPropertyChanged(nameof(ChangeCount));
        OnPropertyChanged(nameof(SaveText));
        SaveCommand.NotifyCanExecuteChanged();
        RestoreCommand.NotifyCanExecuteChanged();
    }

    // A finished update check changes the rows' statuses in place.
    private void OnUpdateStatusesChanged(object? sender, EventArgs e) => _dispatcher.Post(ShowStagedOrder);

    // An update or sync changed the mods folder; its operation already passed the guard.
    private void OnRefreshRequested(object? sender, EventArgs e) =>
        _dispatcher.Post(() => _ = ScanAsync(CancellationToken.None));

    private async Task RefreshAsync()
    {
        if (await _guard.EnsureAsync(Operation.Scan) == GuardDecision.Proceed)
        {
            await ScanAsync(CancellationToken.None);
        }
    }

    // The load order must be known to stage edits; otherwise the guard says what is missing and a scan reads it.
    private async Task<bool> EnsureLoadOrderKnownAsync()
    {
        if (_stagedOrder.Staged is not null)
        {
            return true;
        }

        if (await _guard.EnsureAsync(Operation.EnableDisable) == GuardDecision.Proceed)
        {
            await ScanAsync(CancellationToken.None);
        }

        return _stagedOrder.Staged is not null;
    }

    private async Task ActivateSelectedAsync()
    {
        var rows = Targets(Inactive, active: false);
        if (rows.Count == 0 || !await EnsureLoadOrderKnownAsync())
        {
            return;
        }

        _stagedOrder.Edit(order => _staging.Activate(order, _stagedOrder.Installed, Names(rows)));
        Active.Select(rows);
        SelectedMod = rows[^1];
    }

    private async Task DeactivateSelectedAsync()
    {
        var rows = Targets(Active, active: true);
        if (rows.Count == 0 || !await EnsureLoadOrderKnownAsync())
        {
            return;
        }

        _stagedOrder.Edit(order => _staging.Deactivate(order, Names(rows)));
        Inactive.Select(rows);
        SelectedMod = rows[^1];
    }

    // The selected rows of the list that can move, or the details panel's mod when it is in that list.
    private List<ModRowViewModel> Targets(ModListViewModel list, bool active)
    {
        var rows = list.SelectedInListOrder().Where(row => row.CanBeActive).ToList();
        if (rows.Count == 0 && SelectedMod is { CanBeActive: true } selected && selected.IsActive == active)
        {
            rows.Add(selected);
        }

        return rows;
    }

    private static List<string> Names(IEnumerable<ModRowViewModel> rows) =>
        [.. rows.Select(row => row.Mod.UniqueModName).OfType<string>().Distinct(StringComparer.Ordinal)];

    private Task MoveByAsync(ModRowViewModel row, int offset)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (row.IsActive && row.Mod.UniqueModName is { } name)
        {
            _stagedOrder.Edit(order => _staging.Move(order, _stagedOrder.Installed, name, offset));
        }

        return Task.CompletedTask;
    }

    private async Task AutoSortAsync()
    {
        if (!await EnsureLoadOrderKnownAsync() || _stagedOrder.ToSave() is not { } current)
        {
            return;
        }

        var result = _sorter.Sort(current.Order, InstalledMods);
        if (result.HasCycles)
        {
            await _dialogs.ShowErrorAsync(
                "Can't auto-sort the load order",
                "These mods depend on each other in a circle, so no load order can put each one after its "
                    + "dependencies. Nothing was changed.\n\n"
                    + string.Join("\n", result.Cycles)
                    + "\n\n(\"A → B\" means A depends on B.)",
                ["Close"]);
            return;
        }

        var before = _stagedOrder.ActiveNames;
        _stagedOrder.Edit(order => _staging.Reorder(order, _stagedOrder.Installed, result.Order));
        if (_stagedOrder.ActiveNames.SequenceEqual(before, StringComparer.Ordinal))
        {
            await _dialogs.ShowMessageAsync(
                "Auto-sort",
                "The load order already puts every mod after its dependencies. Nothing was changed.");
        }
        else
        {
            _logger.LogInformation("Auto-sorted the staged load order");
        }
    }

    private async Task CleanUpAsync()
    {
        if (HasChanges)
        {
            await _dialogs.ShowMessageAsync(
                "Clean up mod list",
                "Save or restore your changes to the Active list first: Clean up writes modprefs.json at once.");
            return;
        }

        if (await _guard.EnsureAsync(Operation.CleanUpModList) != GuardDecision.Proceed || IsScanning)
        {
            return;
        }

        await RunExclusiveAsync(CleanUpOnceAsync);
    }

    private async Task CleanUpOnceAsync()
    {
        try
        {
            using (_tracker.Begin("Cleaning up the mod list"))
            {
                var snapshot = await _loader.LoadAsync();
                if (snapshot.Mods.Count == 0)
                {
                    // A missing or unplugged mods folder would otherwise empty the whole load order.
                    Show(snapshot, keepChanges: false);
                    await _dialogs.ShowErrorAsync(
                        "Can't clean up the mod list",
                        "No mods were found in the mods folder, so the mod list was left as it is.",
                        ["Close"]);
                    return;
                }

                var result = await _loadOrderService.CleanUpAsync(snapshot.Mods);
                Show(snapshot with { LoadOrder = result.LoadOrder ?? snapshot.LoadOrder }, keepChanges: false);
                if (result.LoadOrder is not null)
                {
                    await _dialogs.ShowMessageAsync(
                        "Clean up mod list",
                        result.Removed.Count == 0
                            ? "Every entry in the mod list belongs to an installed mod. Nothing was changed."
                            : $"Removed {result.Removed.Count} entries for mods that aren't installed: {string.Join(", ", result.Removed)}.");
                }
            }
        }
        catch (Exception exception) when (exception is ModPrefsUnreadableException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Cleaning up the mod list failed");
            await _dialogs.ShowErrorAsync("Can't clean up the mod list", exception.Message, ["Close"]);
        }
    }

    private async Task CheckLoadFailuresAsync()
    {
        if (await _guard.EnsureAsync(Operation.LoadFailurePanel) != GuardDecision.Proceed)
        {
            return;
        }

        PlayerLogReport? report;
        try
        {
            report = await _playerLog.ReadAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't read Player.log");
            await _dialogs.ShowErrorAsync("Can't read Player.log", exception.Message, ["Close"]);
            return;
        }

        _loadFailures = report;
        ShowStagedOrder();
        if (report is null)
        {
            await _dialogs.ShowMessageAsync(
                "Load failures",
                "The game data folder has no Player.log yet. Start the game once, then check again.");
        }
        else if (await _dialogs.ShowDialogAsync(new PlayerLogCheckViewModel(report, Mods, _shell)) is { } folder
            && Mods.FirstOrDefault(row => row.Folder == folder) is { } shown)
        {
            ShowMod(shown);
        }
    }

    // Selects the row alone, in the list it is in.
    private void ShowMod(ModRowViewModel row)
    {
        (row.IsActive ? Inactive : Active).SelectedRows.Clear();
        (row.IsActive ? Active : Inactive).Select([row]);
        SelectedMod = row;
    }

    private Task SyncAsync(ModListViewModel list)
    {
        var mods = list.SelectedInListOrder().Where(row => row.CanSync).Select(row => row.Mod).ToList();
        return mods.Count == 0 ? Task.CompletedTask : _updates.SyncAsync(mods);
    }

    private Task RemoveSelectedAsync()
    {
        var rows = Inactive.SelectedRows.Count > 0 ? Inactive.SelectedInListOrder()
            : Active.SelectedRows.Count > 0 ? Active.SelectedInListOrder()
            : SelectedMod is { } selected ? [selected]
            : [];
        return RemoveRowsAsync(rows);
    }

    private async Task RemoveRowsAsync(IReadOnlyList<ModRowViewModel> rows)
    {
        var mods = rows.Select(row => row.Mod).ToList();
        if (mods.Count > 0 && await _removal.RemoveAsync(mods) > 0)
        {
            await ScanAsync(CancellationToken.None);
        }
    }

    // Removes the other copies one by one through the removal workflow, which guards, confirms and reports each.
    private async Task KeepThisCopyAsync()
    {
        if (SelectedMod is not { Mod.UniqueModName: { } name } keep)
        {
            return;
        }

        var others = Mods.Where(row => row != keep && row.Mod.UniqueModName == name).Select(row => row.Mod).ToList();
        var removed = 0;
        foreach (var mod in others)
        {
            if (!await _removal.RemoveAsync(mod))
            {
                break;
            }

            removed++;
        }

        if (removed > 0)
        {
            await ScanAsync(CancellationToken.None);
        }
    }

    private Task OpenFolderAsync() =>
        SelectedMod is { } row ? _folders.OpenAsync(row.Mod.FolderPath, "the mod's folder") : Task.CompletedTask;

    private Task OpenWebPageAsync() =>
        SelectedMod is { } row && _pageLinks.WebPage(row.Mod.Source) is { } page
            ? _pages.OpenAsync(page, "the mod's page")
            : Task.CompletedTask;

    private Task OpenSteamPageAsync() =>
        SelectedMod is { } row && _pageLinks.SteamClientPage(row.Mod.Source) is { } page
            ? _pages.OpenAsync(page, "the mod's page in Steam")
            : Task.CompletedTask;

    // A scan requested while another scan or Clean up runs waits for one more scan after it: several requests during
    // one run share that scan, and each caller returns once it has finished, so it sees the fresh library.
    private async Task ScanAsync(CancellationToken cancellationToken)
    {
        if (IsScanning)
        {
            _pendingScan ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await _pendingScan.Task;
            return;
        }

        await RunExclusiveAsync(() => ScanOnceAsync(cancellationToken));
    }

    // Runs work (a scan or Clean up) with IsScanning set, then the scans requested meanwhile, until none is pending.
    private async Task RunExclusiveAsync(Func<Task> work)
    {
        IsScanning = true;
        try
        {
            await work();
        }
        finally
        {
            try
            {
                while (_pendingScan is { } pending)
                {
                    _pendingScan = null;
                    try
                    {
                        await ScanOnceAsync(CancellationToken.None);
                    }
                    finally
                    {
                        pending.TrySetResult();
                    }
                }
            }
            finally
            {
                IsScanning = false;

                // Only when a follow-up scan threw: its newer requesters don't wait forever.
                _pendingScan?.TrySetResult();
                _pendingScan = null;
            }
        }
    }

    private async Task ScanOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            LibrarySnapshot snapshot;
            PlayerLogReport? loadFailures;
            using (_tracker.Begin("Scanning mods"))
            {
                snapshot = await _loader.LoadAsync(cancellationToken);
                loadFailures = await ReadLoadFailuresQuietlyAsync(cancellationToken);
            }

            _loadFailures = loadFailures;
            Show(snapshot, keepChanges: true);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Scanned the mods folder: {ModCount} mods, {ProblemCount} problems",
                    snapshot.Mods.Count,
                    snapshot.Problems.Count);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Couldn't scan the mods folder");
            await _dialogs.ShowErrorAsync("Can't scan the mods folder", exception.Message, ["Close"]);
        }
    }

    // A scan reads Player.log when the load-failure panel's settings are valid, without a dialog otherwise.
    private async Task<PlayerLogReport?> ReadLoadFailuresQuietlyAsync(CancellationToken cancellationToken)
    {
        if (!(await _preflight.CheckAsync(Operation.LoadFailurePanel, cancellationToken)).CanStart)
        {
            return null;
        }

        try
        {
            return await _playerLog.ReadAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't read Player.log; load failures aren't shown");
            return null;
        }
    }

    // New rows for a fresh scan; the selection moves to the new row of the same folder.
    private void Show(LibrarySnapshot snapshot, bool keepChanges)
    {
        var selectedFolder = SelectedMod?.Folder;
        var inactiveFolders = Inactive.SelectedRows.Select(row => row.Folder).ToHashSet(StringComparer.Ordinal);
        var activeFolders = Active.SelectedRows.Select(row => row.Folder).ToHashSet(StringComparer.Ordinal);
        _rebuildingRows = true;
        try
        {
            ShowRows(snapshot, keepChanges, selectedFolder, inactiveFolders, activeFolders);
        }
        finally
        {
            _rebuildingRows = false;
        }

        ShowThumbnail(SelectedMod);
        OnPropertyChanged(nameof(HasNoMods));
    }

    private void ShowRows(
        LibrarySnapshot snapshot,
        bool keepChanges,
        string? selectedFolder,
        HashSet<string> inactiveFolders,
        HashSet<string> activeFolders)
    {
        ClearMods();
        InstalledMods = snapshot.Mods;
        _scanProblems = snapshot.Problems;
        foreach (var mod in snapshot.Mods)
        {
            Mods.Add(CreateRow(mod));
        }

        _stagedOrder.Reset(
            snapshot.LoadOrder,
            [.. snapshot.Mods.Select(mod => mod.UniqueModName).OfType<string>().Distinct(StringComparer.Ordinal)],
            keepChanges);

        // Reset raised Changed, which showed the lists; put the selection back.
        Inactive.Select(Mods.Where(row => inactiveFolders.Contains(row.Folder)));
        Active.Select(Mods.Where(row => activeFolders.Contains(row.Folder)));
        SelectedMod = Mods.FirstOrDefault(row => row.Folder == selectedFolder);
    }

    // Puts every row in its list for the staged load order and refreshes statuses and warnings.
    private void ShowStagedOrder()
    {
        var active = _stagedOrder.ActiveNames;
        var position = active.Select((name, index) => (name, index))
            .ToDictionary(item => item.name, item => item.index + 1, StringComparer.Ordinal);
        foreach (var row in Mods)
        {
            var status = _statusResolver.Resolve(row.Mod, _stagedOrder.Staged);
            var place = row.Mod.UniqueModName is { } name && position.TryGetValue(name, out var found) ? found : (int?)null;
            row.SetLoadState(place is not null, place, status, _formatter.FormatStatus(status));
            var failure = _loadFailures?.Failures.FirstOrDefault(item => IsSameFolder(item.Folder, row.Folder));
            row.SetLoadFailure(failure is null ? null : _formatter.FormatLoadFailure(failure, _loadFailures!.LoggedAt));
            row.SetBanWarning(
                row.Mod.Source is WorkshopModSource && _updateStatuses.Get(row.Folder) is { Kind: RemoteModVersionKind.Banned } ban
                    ? _formatter.FormatBan(ban.BanReason)
                    : null);
        }

        ShowProblems();
        Active.SetRows([.. Mods.Where(row => row.IsActive).OrderBy(row => row.LoadPosition)]);
        Inactive.SetRows([.. Mods.Where(row => !row.IsActive).OrderBy(row => row.CanBeActive ? 0 : 1)]);
        OnPropertyChanged(nameof(InactiveSummary));
        OnPropertyChanged(nameof(ActiveSummary));
        OnPropertyChanged(nameof(WarningCount));
        OnPropertyChanged(nameof(WarningSummary));
        OnPropertyChanged(nameof(HasWarnings));
        Inactive.SetEmptyText(Mods.Count == 0 ? NoModsText : AllActiveText);
        OnPropertyChanged(nameof(UpdateCount));
        OnPropertyChanged(nameof(HasUpdates));
        NotifySelectionCommands();
    }

    // The scan's problems, re-checked against the staged load order (a missing dependency depends on who is active).
    private void ShowProblems()
    {
        var problems = _stagedOrder.Staged is { } staged ? _problemDetector.Detect(InstalledMods, staged) : _scanProblems;
        foreach (var row in Mods)
        {
            var mine = problems.Where(problem => problem.Folders.Contains(row.Folder, StringComparer.Ordinal)).ToList();
            row.SetProblems(
                mine.Count == 0 ? null : string.Join("\n", mine.Select(_formatter.FormatProblem)),
                mine.Any(problem => problem.Kind == ModProblemKind.DuplicateUniqueModName));
        }
    }

    private ModRowViewModel CreateRow(InstalledMod mod) =>
        new(
            mod,
            _formatter.FormatTitle(mod),
            _formatter.FormatSource(mod.Source),
            this)
        {
            IsNew = mod.State?.InstalledAt >= _sessionStart && !_seenFolders.Contains(mod.Folder),
        };

    private void ClearMods()
    {
        _syncingSelection = true;
        try
        {
            SelectedMod = null;
            Inactive.SelectedRows.Clear();
            Active.SelectedRows.Clear();
            Inactive.SetRows([]);
            Active.SetRows([]);
        }
        finally
        {
            _syncingSelection = false;
        }

        Mods.Clear();
    }

    private static bool IsSameFolder(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}