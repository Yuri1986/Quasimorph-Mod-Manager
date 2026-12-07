using System.Collections.ObjectModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.Library.Models;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Removal.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Models;
using QMM.Core.LoadOrder.Abstractions;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;
using QMM.Core.Time.Abstractions;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// The main window's library: the installed mods split into the Inactive and the Active list, the selection (shown by
/// the details panel, <see cref="Details" />), and the staged load order that Save writes to <c>modprefs.json</c> and
/// Restore drops. Filled by a scan at startup and by Refresh. Register it as a singleton (shared state, and it owns the
/// details panel, which owns the selected mod's thumbnail).
/// </summary>
public sealed partial class LibraryViewModel
    : ObservableObject, IModRowActions, IModDetailsHost, ILibraryState, ILibraryCommands, IDisposable
{
    private const string NoModsText = "No mods installed yet. Use Add mod or Workshop to get some.";
    private const string AllActiveText = "Every installed mod is active.";

    private readonly ILibraryLoader _loader;
    private readonly ILoadOrderService _loadOrderService;
    private readonly ILoadOrderStaging _staging;
    private readonly ILoadOrderSorter _sorter;
    private readonly IStagedLoadOrder _stagedOrder;
    private readonly IModRowDecorator _rowDecorator;
    private readonly IModDisplayFormatter _formatter;
    private readonly IOperationGuard _guard;
    private readonly IOperationPreflight _preflight;
    private readonly IOperationTracker _tracker;
    private readonly IModRemovalWorkflow _removal;
    private readonly IModListCleanUpWorkflow _cleanUp;
    private readonly IPlayerLogCheckWorkflow _playerLogCheck;
    private readonly IDialogService _dialogs;
    private readonly IModUpdateStatusCache _updateStatuses;
    private readonly ILibraryRefreshRequests _refreshRequests;
    private readonly ModUpdatesViewModel _updates;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<LibraryViewModel> _logger;
    private readonly DateTimeOffset _sessionStart;
    private readonly HashSet<string> _seenFolders = new(StringComparer.Ordinal);
    private IReadOnlyList<ModProblem> _scanProblems = [];
    private PlayerLogReport? _loadFailures;
    private bool _syncingSelection;
    private bool _rebuildingRows;
    private TaskCompletionSource? _pendingScan;

    public LibraryViewModel(
        ILibraryLoader loader,
        ILoadOrderService loadOrderService,
        ILoadOrderStaging staging,
        ILoadOrderSorter sorter,
        IStagedLoadOrder stagedOrder,
        IModRowDecorator rowDecorator,
        IModDisplayFormatter formatter,
        IModDetailsViewModelFactory detailsFactory,
        IOperationGuard guard,
        IOperationPreflight preflight,
        IOperationTracker tracker,
        IModRemovalWorkflow removal,
        IModListCleanUpWorkflow cleanUp,
        IPlayerLogCheckWorkflow playerLogCheck,
        IDialogService dialogs,
        IModUpdateStatusCache updateStatuses,
        ILibraryRefreshRequests refreshRequests,
        ModUpdatesViewModel updates,
        IClock clock,
        IUiDispatcher dispatcher,
        ILogger<LibraryViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(loadOrderService);
        ArgumentNullException.ThrowIfNull(staging);
        ArgumentNullException.ThrowIfNull(sorter);
        ArgumentNullException.ThrowIfNull(stagedOrder);
        ArgumentNullException.ThrowIfNull(rowDecorator);
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentNullException.ThrowIfNull(detailsFactory);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(preflight);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(removal);
        ArgumentNullException.ThrowIfNull(cleanUp);
        ArgumentNullException.ThrowIfNull(playerLogCheck);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(updateStatuses);
        ArgumentNullException.ThrowIfNull(refreshRequests);
        ArgumentNullException.ThrowIfNull(updates);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(logger);
        _loader = loader;
        _loadOrderService = loadOrderService;
        _staging = staging;
        _sorter = sorter;
        _stagedOrder = stagedOrder;
        _rowDecorator = rowDecorator;
        _formatter = formatter;
        _guard = guard;
        _preflight = preflight;
        _tracker = tracker;
        _removal = removal;
        _cleanUp = cleanUp;
        _playerLogCheck = playerLogCheck;
        _dialogs = dialogs;
        _updateStatuses = updateStatuses;
        _refreshRequests = refreshRequests;
        _updates = updates;
        _dispatcher = dispatcher;
        _logger = logger;
        _sessionStart = clock.UtcNow;

        Inactive = new ModListViewModel(NoModsText);
        Active = new ModListViewModel("No mod is active. Select mods on the left and press ».");
        Details = detailsFactory.Create(this);

        Inactive.SelectionChanged += OnInactiveSelectionChanged;
        Active.SelectionChanged += OnActiveSelectionChanged;
        _stagedOrder.Changed += OnStagedOrderChanged;
        _updateStatuses.Changed += OnUpdateStatusesChanged;
        _refreshRequests.Requested += OnRefreshRequested;
    }

    /// <summary>
    /// Raised after Save wrote the staged load order to <c>modprefs.json</c>.
    /// </summary>
    public event EventHandler? LoadOrderSaved;

    /// <summary>
    /// The installed mods the staged load order doesn't load, in scan order (mods without a manifest last).
    /// </summary>
    public ModListViewModel Inactive { get; }

    /// <summary>
    /// The mods the staged load order loads, in load order.
    /// </summary>
    public ModListViewModel Active { get; }

    /// <summary>
    /// The details panel, which shows <see cref="SelectedMod" />. The library owns (and disposes) it.
    /// </summary>
    public ModDetailsViewModel Details { get; }

    /// <summary>
    /// Every row, in scan order.
    /// </summary>
    public ObservableCollection<ModRowViewModel> Mods { get; } = [];

    /// <summary>
    /// The mod shown in the details panel: the row selected last, in either list.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveSelectedCommand))]
    public partial ModRowViewModel? SelectedMod { get; set; }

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

    /// <inheritdoc />
    IReadOnlyList<ModRowViewModel> IModDetailsHost.Mods => Mods;

    private bool CanRefresh => !IsScanning;

    private bool HasSelectedMod => SelectedMod is not null;

    private bool CanSyncInactive => Inactive.SyncableCount > 0;

    private bool CanSyncActive => Active.SyncableCount > 0;

    private bool CanRemoveInactive => Inactive.SelectedRows.Count > 0;

    private bool CanRemoveActive => Active.SelectedRows.Count > 0;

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

    /// <inheritdoc />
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

    /// <inheritdoc />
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
                        "The game data folder isn't set, so modprefs.json can't be written.");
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
            await _dialogs.ShowErrorAsync("Can't save the load order", exception.Message);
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

    /// <inheritdoc />
    Task IModDetailsHost.RescanAsync() => ScanAsync(CancellationToken.None);

    /// <summary>
    /// Releases the details panel (and with it the selected mod's thumbnail) and stops listening.
    /// </summary>
    public void Dispose()
    {
        Inactive.SelectionChanged -= OnInactiveSelectionChanged;
        Active.SelectionChanged -= OnActiveSelectionChanged;
        _stagedOrder.Changed -= OnStagedOrderChanged;
        _updateStatuses.Changed -= OnUpdateStatusesChanged;
        _refreshRequests.Requested -= OnRefreshRequested;
        ClearMods();
        Details.Dispose();
    }

    partial void OnSelectedModChanged(ModRowViewModel? value)
    {
        if (value is not null)
        {
            _seenFolders.Add(value.Folder);
            value.IsNew = false;
        }

        // A rescan replaces the rows; Show puts the re-selected row in the details panel once it is done.
        if (!_rebuildingRows)
        {
            Details.Show(value);
        }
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

    /// <summary>
    /// Refresh: scans again, through the operation guard (the Scan operation). Staged edits are kept.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync()
    {
        if (await _guard.EnsureAsync(Operation.Scan) == GuardDecision.Proceed)
        {
            await ScanAsync(CancellationToken.None);
        }
    }

    /// <summary>
    /// Save: writes the staged load order (the Enable/disable and Reorder operations).
    /// </summary>
    [RelayCommand(CanExecute = nameof(HasChanges))]
    private async Task SaveAsync() => await SaveChangesAsync();

    /// <summary>
    /// Restore: drops the staged edits.
    /// </summary>
    [RelayCommand(CanExecute = nameof(HasChanges))]
    private void Restore() => _stagedOrder.Restore();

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

    /// <summary>
    /// »: activates the selected inactive mods, at the end of the load order (staged).
    /// </summary>
    [RelayCommand]
    private async Task ActivateAsync()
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

    /// <summary>
    /// «: deactivates the selected active mods (staged).
    /// </summary>
    [RelayCommand]
    private async Task DeactivateAsync()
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

    /// <summary>
    /// ↑ and Alt+Up: moves the selected active mod up (staged).
    /// </summary>
    [RelayCommand]
    private Task MoveUpAsync() => SelectedMod is { } row ? MoveUpAsync(row) : Task.CompletedTask;

    /// <summary>
    /// ↓ and Alt+Down: moves the selected active mod down (staged).
    /// </summary>
    [RelayCommand]
    private Task MoveDownAsync() => SelectedMod is { } row ? MoveDownAsync(row) : Task.CompletedTask;

    private Task MoveByAsync(ModRowViewModel row, int offset)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (row.IsActive && row.Mod.UniqueModName is { } name)
        {
            _stagedOrder.Edit(order => _staging.Move(order, _stagedOrder.Installed, name, offset));
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Auto-sort: puts every active mod after its dependencies (staged).
    /// </summary>
    [RelayCommand]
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
                    + "\n\n(\"A → B\" means A depends on B.)");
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

    /// <summary>
    /// Clean up mod list: removes the entries for mods that aren't installed (the Clean up operation; written at once).
    /// Runs like a scan, so scans requested meanwhile wait for it.
    /// </summary>
    [RelayCommand]
    private async Task CleanUpAsync()
    {
        if (!await _cleanUp.CanStartAsync(HasChanges) || IsScanning)
        {
            return;
        }

        await RunExclusiveAsync(() => _cleanUp.CleanUpAsync(snapshot => Show(snapshot, keepChanges: false)));
    }

    /// <summary>
    /// Check Player.log: reads the load failures of the last game start (the load-failure panel operation); the
    /// dialog's "Show mod" selects that mod.
    /// </summary>
    [RelayCommand]
    private async Task CheckLoadFailuresAsync()
    {
        var folder = await _playerLogCheck.CheckAsync(Mods, report =>
        {
            _loadFailures = report;
            ShowStagedOrder();
        });
        if (folder is not null && Mods.FirstOrDefault(row => row.Folder == folder) is { } shown)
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

    /// <summary>
    /// The Inactive selection bar's Sync: reinstalls the selected unknown-baseline mods.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanSyncInactive))]
    private Task SyncInactiveAsync() => SyncAsync(Inactive);

    /// <summary>
    /// The Active selection bar's Sync.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanSyncActive))]
    private Task SyncActiveAsync() => SyncAsync(Active);

    private Task SyncAsync(ModListViewModel list)
    {
        var mods = list.SelectedInListOrder().Where(row => row.CanSync).Select(row => row.Mod).ToList();
        return mods.Count == 0 ? Task.CompletedTask : _updates.SyncAsync(mods);
    }

    /// <summary>
    /// The Inactive selection bar's Remove: removes every selected inactive mod after one confirmation.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanRemoveInactive))]
    private Task RemoveInactiveAsync() => RemoveRowsAsync(Inactive.SelectedInListOrder());

    /// <summary>
    /// The Active selection bar's Remove.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanRemoveActive))]
    private Task RemoveActiveAsync() => RemoveRowsAsync(Active.SelectedInListOrder());

    /// <summary>
    /// The details panel's Remove and the Delete key: removes the selected mods of the list the selection is in.
    /// </summary>
    [RelayCommand(CanExecute = nameof(HasSelectedMod))]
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
                loadFailures = await _playerLogCheck.ReadQuietlyAsync(cancellationToken);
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
            await _dialogs.ShowErrorAsync("Can't scan the mods folder", exception.Message);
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

        Details.Show(SelectedMod);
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
        _rowDecorator.Decorate(
            Mods,
            new ModRowDecoration(_stagedOrder.Staged, _stagedOrder.ActiveNames, InstalledMods, _scanProblems, _loadFailures));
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
}