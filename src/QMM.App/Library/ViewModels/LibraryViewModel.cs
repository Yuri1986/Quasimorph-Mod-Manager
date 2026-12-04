using System.Collections.ObjectModel;
using System.Collections.Specialized;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Removal.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Abstractions;
using QMM.Core.LoadFailures.Models;
using QMM.Core.LoadOrder.Abstractions;
using QMM.Core.LoadOrder.Models;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// The main window's library: the installed mods in load order and the Problems panel, filled by a scan at startup
/// and by Refresh. Enabling, disabling and reordering write the game's <c>modprefs.json</c> and update the rows in
/// place. Register it as a singleton (shared state, and it owns the rows' thumbnails).
/// </summary>
public sealed partial class LibraryViewModel : ObservableObject, IModRowActions, IDisposable
{
    private const int ThumbnailWidth = 64;

    private readonly ILibraryLoader _loader;
    private readonly IModStatusResolver _statusResolver;
    private readonly IModProblemDetector _problemDetector;
    private readonly ILoadOrderService _loadOrderService;
    private readonly IPlayerLogReader _playerLog;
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
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<LibraryViewModel> _logger;

    private IReadOnlyList<InstalledMod> _mods = [];
    private ModLoadOrder? _loadOrder;
    private IReadOnlyList<ModProblem> _scanProblems = [];
    private PlayerLogReport? _loadFailures;

    public LibraryViewModel(
        ILibraryLoader loader,
        IModStatusResolver statusResolver,
        IModProblemDetector problemDetector,
        ILoadOrderService loadOrderService,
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
        IUiDispatcher dispatcher,
        ILogger<LibraryViewModel> logger)
    {
        _loader = loader;
        _statusResolver = statusResolver;
        _problemDetector = problemDetector;
        _loadOrderService = loadOrderService;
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
        _dispatcher = dispatcher;
        _logger = logger;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsScanning);
        AutoSortCommand = new AsyncRelayCommand(AutoSortAsync);
        CleanUpCommand = new AsyncRelayCommand(CleanUpAsync);
        CheckLoadFailuresCommand = new AsyncRelayCommand(CheckLoadFailuresAsync);
        SyncSelectedCommand = new AsyncRelayCommand(SyncSelectedAsync, () => SelectedToSync().Count > 0);
        RemoveSelectedCommand = new AsyncRelayCommand(RemoveSelectedAsync, () => SelectedMods.Count > 0);
        SelectedMods.CollectionChanged += OnSelectionChanged;
        _updateStatuses.Changed += OnUpdateStatusesChanged;
        _refreshRequests.Requested += OnRefreshRequested;
    }

    /// <summary>
    /// The installed mods, one per folder: first in load order, then the mods missing from it and the folders without
    /// a manifest, each by folder name.
    /// </summary>
    public ObservableCollection<ModRowViewModel> Mods { get; } = [];

    /// <summary>
    /// The Problems panel's entries, the <c>Player.log</c> load failures last.
    /// </summary>
    public ObservableCollection<ModProblemViewModel> Problems { get; } = [];

    /// <summary>
    /// The selected row; Alt+Up and Alt+Down move it.
    /// </summary>
    [ObservableProperty]
    public partial ModRowViewModel? SelectedMod { get; set; }

    /// <summary>
    /// Every selected row (Ctrl+click and Shift+click select several), in the order they were selected. The selection
    /// bar's Sync and Remove act on them.
    /// </summary>
    public ObservableCollection<ModRowViewModel> SelectedMods { get; } = [];

    /// <summary>
    /// Whether the selection bar shows: at least one row is selected.
    /// </summary>
    public bool HasSelection => SelectedMods.Count > 0;

    /// <summary>
    /// The selection bar's text: "3 mods selected".
    /// </summary>
    public string SelectionText => SelectedMods.Count == 1 ? "1 mod selected" : $"{SelectedMods.Count} mods selected";

    /// <summary>
    /// The selection bar's Sync label, with the number of selected mods that have an unknown baseline.
    /// </summary>
    public string SyncSelectedText => $"Sync ({SelectedToSync().Count})";

    /// <summary>
    /// The selection bar's Remove label, with the number of selected mods.
    /// </summary>
    public string RemoveSelectedText => $"Remove ({SelectedMods.Count})...";

    /// <summary>
    /// Whether a scan is running.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    public partial bool IsScanning { get; private set; }

    /// <summary>
    /// The Problems panel's header, with the number of problems.
    /// </summary>
    public string ProblemsHeader => Problems.Count == 0 ? "Problems" : $"Problems ({Problems.Count})";

    /// <summary>
    /// Whether the Problems panel has nothing to show.
    /// </summary>
    public bool HasNoProblems => Problems.Count == 0;

    /// <summary>
    /// Whether the list has no mods.
    /// </summary>
    public bool HasNoMods => Mods.Count == 0;

    /// <summary>
    /// Mods → Refresh: scans again, through the operation guard (the Scan operation).
    /// </summary>
    public IAsyncRelayCommand RefreshCommand { get; }

    /// <summary>
    /// Mods → Auto-sort load order: puts every mod after its dependencies (the Reorder operation).
    /// </summary>
    public IAsyncRelayCommand AutoSortCommand { get; }

    /// <summary>
    /// Mods → Clean up mod list: removes the entries for mods that aren't installed (the Clean up operation).
    /// </summary>
    public IAsyncRelayCommand CleanUpCommand { get; }

    /// <summary>
    /// The Problems panel's "Check Player.log": reads the load failures of the last game start (the load-failure panel
    /// operation).
    /// </summary>
    public IAsyncRelayCommand CheckLoadFailuresCommand { get; }

    /// <summary>
    /// The selection bar's Sync: reinstalls the selected mods that have an unknown baseline, together (the Sync unknown
    /// operation). Selected mods with another status are left alone.
    /// </summary>
    public IAsyncRelayCommand SyncSelectedCommand { get; }

    /// <summary>
    /// The selection bar's Remove and the Delete key: removes every selected mod after one confirmation (the Remove
    /// operation), then scans again.
    /// </summary>
    public IAsyncRelayCommand RemoveSelectedCommand { get; }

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
    /// Drag and drop: moves <paramref name="row" /> to where <paramref name="target" /> is, after it when dragged down
    /// and before it when dragged up (the Reorder operation).
    /// </summary>
    public Task MoveAsync(ModRowViewModel row, ModRowViewModel target)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(target);

        var placement = Mods.IndexOf(row) < Mods.IndexOf(target) ? LoadOrderPlacement.After : LoadOrderPlacement.Before;
        return MoveAsync(row, target, placement);
    }

    /// <inheritdoc />
    public async Task ToggleEnabledAsync(ModRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        try
        {
            if (row.Mod.UniqueModName is not { } name || await _guard.EnsureAsync(Operation.EnableDisable) != GuardDecision.Proceed)
            {
                return;
            }

            if (row.IsEnabled is not { } enabled)
            {
                // The load order wasn't known at the last scan (for example the game data folder was set since).
                await ScanAsync(CancellationToken.None);
                return;
            }

            await EditLoadOrderAsync(
                enabled ? $"Disabling {name}" : $"Enabling {name}",
                () => _loadOrderService.SetEnabledAsync(name, !enabled));
        }
        finally
        {
            row.RefreshEnabled();
        }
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
    public Task MoveUpAsync(ModRowViewModel row) => MoveNextToNeighbourAsync(row, -1);

    /// <inheritdoc />
    public Task MoveDownAsync(ModRowViewModel row) => MoveNextToNeighbourAsync(row, 1);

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
    /// Releases the rows' thumbnails and stops listening to update checks and refresh requests.
    /// </summary>
    public void Dispose()
    {
        SelectedMods.CollectionChanged -= OnSelectionChanged;
        _updateStatuses.Changed -= OnUpdateStatusesChanged;
        _refreshRequests.Requested -= OnRefreshRequested;
        ClearMods();
    }

    // A finished update check changes the rows' statuses in place.
    private void OnUpdateStatusesChanged(object? sender, EventArgs e) => _dispatcher.Post(() =>
    {
        foreach (var row in Mods)
        {
            UpdateLoadState(row);
        }

        // A row's status decides whether Sync applies to it.
        RefreshSelectionState();
    });

    private void RefreshSelectionState()
    {
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(SelectionText));
        OnPropertyChanged(nameof(SyncSelectedText));
        OnPropertyChanged(nameof(RemoveSelectedText));
        SyncSelectedCommand.NotifyCanExecuteChanged();
        RemoveSelectedCommand.NotifyCanExecuteChanged();
    }

    private void OnSelectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => RefreshSelectionState();

    // In list order, so the confirmation and the sync see the mods as the library shows them.
    private List<ModRowViewModel> SelectedInListOrder() => [.. Mods.Where(SelectedMods.Contains)];

    private List<InstalledMod> SelectedToSync() =>
        [.. SelectedInListOrder().Where(row => row.CanSync).Select(row => row.Mod)];

    private Task SyncSelectedAsync()
    {
        var mods = SelectedToSync();
        return mods.Count == 0 ? Task.CompletedTask : _updates.SyncAsync(mods);
    }

    private async Task RemoveSelectedAsync()
    {
        var mods = SelectedInListOrder().Select(row => row.Mod).ToList();
        if (mods.Count > 0 && await _removal.RemoveAsync(mods) > 0)
        {
            await ScanAsync(CancellationToken.None);
        }
    }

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

    // Removes the other copies one by one through the removal workflow, which guards, confirms and reports each.
    private async Task KeepAsync(ModProblem duplicate, string folderToKeep)
    {
        var toRemove = Mods
            .Where(row => duplicate.Folders.Contains(row.Folder, StringComparer.Ordinal) && row.Folder != folderToKeep)
            .Select(row => row.Mod)
            .ToList();
        var removed = 0;
        foreach (var mod in toRemove)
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

    // Move up / down: next to the nearest row in that direction that is another mod with a manifest.
    private Task MoveNextToNeighbourAsync(ModRowViewModel row, int direction)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (row.Mod.UniqueModName is not { } name)
        {
            return Task.CompletedTask;
        }

        for (var index = Mods.IndexOf(row) + direction; index >= 0 && index < Mods.Count; index += direction)
        {
            if (Mods[index].Mod.UniqueModName is { } other && other != name)
            {
                return MoveAsync(row, Mods[index], direction < 0 ? LoadOrderPlacement.Before : LoadOrderPlacement.After);
            }
        }

        return Task.CompletedTask;
    }

    private async Task MoveAsync(ModRowViewModel row, ModRowViewModel target, LoadOrderPlacement placement)
    {
        if (row.Mod.UniqueModName is not { } name
            || target.Mod.UniqueModName is not { } anchor
            || name == anchor
            || await _guard.EnsureAsync(Operation.Reorder) != GuardDecision.Proceed)
        {
            return;
        }

        if (_loadOrder is null)
        {
            await ScanAsync(CancellationToken.None);
            return;
        }

        await EditLoadOrderAsync($"Moving {name}", () => _loadOrderService.MoveAsync(name, anchor, placement));
    }

    private async Task AutoSortAsync()
    {
        if (await _guard.EnsureAsync(Operation.Reorder) != GuardDecision.Proceed)
        {
            return;
        }

        await RunOnFreshScanAsync("Can't auto-sort the load order", "Sorting the load order", async snapshot =>
        {
            var result = await _loadOrderService.AutoSortAsync(snapshot.Mods);
            ShowWrittenOrder(snapshot, result.LoadOrder);
            if (result.Cycles.Count > 0)
            {
                await _dialogs.ShowErrorAsync(
                    "Can't auto-sort the load order",
                    "These mods depend on each other in a circle, so no load order can put each one after its "
                        + "dependencies. Nothing was changed.\n\n"
                        + string.Join("\n", result.Cycles)
                        + "\n\n(\"A → B\" means A depends on B.)",
                    ["Close"]);
            }
            else if (result.LoadOrder is not null && !result.Changed)
            {
                await _dialogs.ShowMessageAsync(
                    "Auto-sort load order",
                    "The load order already puts every mod after its dependencies. Nothing was changed.");
            }
        });
    }

    private async Task CleanUpAsync()
    {
        if (await _guard.EnsureAsync(Operation.CleanUpModList) != GuardDecision.Proceed)
        {
            return;
        }

        await RunOnFreshScanAsync("Can't clean up the mod list", "Cleaning up the mod list", async snapshot =>
        {
            if (snapshot.Mods.Count == 0)
            {
                // A missing or unplugged mods folder would otherwise empty the whole load order.
                Show(snapshot);
                await _dialogs.ShowErrorAsync(
                    "Can't clean up the mod list",
                    "No mods were found in the mods folder, so the mod list was left as it is.",
                    ["Close"]);
                return;
            }

            var result = await _loadOrderService.CleanUpAsync(snapshot.Mods);
            ShowWrittenOrder(snapshot, result.LoadOrder);
            if (result.LoadOrder is not null)
            {
                await _dialogs.ShowMessageAsync(
                    "Clean up mod list",
                    result.Removed.Count == 0
                        ? "Every entry in the mod list belongs to an installed mod. Nothing was changed."
                        : $"Removed {result.Removed.Count} entries for mods that aren't installed: {string.Join(", ", result.Removed)}.");
            }
        });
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

        ShowLoadFailures(report);
        if (report is null)
        {
            await _dialogs.ShowMessageAsync(
                "Load failures",
                "The game data folder has no Player.log yet. Start the game once, then check again.");
        }
        else if (report.Failures.Count == 0)
        {
            await _dialogs.ShowMessageAsync(
                "Load failures",
                "Player.log lists no mods that failed to load at the last game start.");
        }
    }

    // Scans, runs the edit on the fresh scan, and reports a failed scan or an unreadable modprefs.json.
    private async Task RunOnFreshScanAsync(string errorTitle, string activity, Func<LibrarySnapshot, Task> edit)
    {
        if (IsScanning)
        {
            return;
        }

        IsScanning = true;
        try
        {
            using (_tracker.Begin(activity))
            {
                await edit(await _loader.LoadAsync());
            }
        }
        catch (Exception exception) when (exception is ModPrefsUnreadableException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "{Activity} failed", activity);
            await _dialogs.ShowErrorAsync(errorTitle, exception.Message, ["Close"]);
        }
        finally
        {
            IsScanning = false;
        }
    }

    private async Task EditLoadOrderAsync(string activity, Func<Task<ModLoadOrder?>> edit)
    {
        try
        {
            ModLoadOrder? result;
            using (_tracker.Begin(activity))
            {
                result = await edit();
            }

            if (result is null)
            {
                await _dialogs.ShowErrorAsync(
                    "Can't change the load order",
                    "The game data folder isn't set, so modprefs.json can't be written.",
                    ["Close"]);
                return;
            }

            ApplyLoadOrder(result);
        }
        catch (Exception exception) when (exception is ModPrefsUnreadableException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "{Activity} failed", activity);
            await _dialogs.ShowErrorAsync("Can't change the load order", exception.Message, ["Close"]);
        }
    }

    private async Task ScanAsync(CancellationToken cancellationToken)
    {
        if (IsScanning)
        {
            return;
        }

        IsScanning = true;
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
            Show(snapshot);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Scanned the mods folder: {ModCount} mods, {ProblemCount} problems",
                    snapshot.Mods.Count,
                    Problems.Count);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Couldn't scan the mods folder");
            await _dialogs.ShowErrorAsync("Can't scan the mods folder", exception.Message, ["Close"]);
        }
        finally
        {
            IsScanning = false;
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

    private void Show(LibrarySnapshot snapshot)
    {
        ClearMods();
        _mods = snapshot.Mods;
        _loadOrder = snapshot.LoadOrder;
        var rows = snapshot.Mods.Select(CreateRow).ToList();
        foreach (var row in rows)
        {
            UpdateLoadState(row);
            UpdateLoadFailure(row);
        }

        foreach (var row in InDisplayOrder(rows))
        {
            Mods.Add(row);
        }

        ShowProblems(snapshot.Problems);
        OnPropertyChanged(nameof(HasNoMods));
    }

    // After auto-sort or clean up: the fresh scan's rows with the order that was written.
    private void ShowWrittenOrder(LibrarySnapshot snapshot, ModLoadOrder? written)
    {
        Show(snapshot);
        if (written is not null)
        {
            ApplyLoadOrder(written);
        }
    }

    // A changed load order updates the rows in place, so the selection and the thumbnails stay.
    private void ApplyLoadOrder(ModLoadOrder loadOrder)
    {
        _loadOrder = loadOrder;
        var selected = SelectedMod;
        var selectedRows = SelectedMods.ToList();
        foreach (var row in Mods)
        {
            UpdateLoadState(row);
        }

        var sorted = InDisplayOrder(Mods);
        for (var index = 0; index < sorted.Count; index++)
        {
            var current = Mods.IndexOf(sorted[index]);
            if (current != index)
            {
                Mods.Move(current, index);
            }
        }

        SelectedMod = selected;
        foreach (var row in selectedRows.Where(row => !SelectedMods.Contains(row)))
        {
            SelectedMods.Add(row);
        }

        ShowProblems(_problemDetector.Detect(_mods, loadOrder));
    }

    private void ShowLoadFailures(PlayerLogReport? report)
    {
        _loadFailures = report;
        foreach (var row in Mods)
        {
            UpdateLoadFailure(row);
        }

        ShowProblems(_scanProblems);
    }

    private void ShowProblems(IReadOnlyList<ModProblem> problems)
    {
        _scanProblems = problems;
        Problems.Clear();
        foreach (var problem in problems.Concat(LoadFailureProblems()))
        {
            Problems.Add(CreateProblem(problem));
        }

        OnPropertyChanged(nameof(HasNoProblems));
        OnPropertyChanged(nameof(ProblemsHeader));
    }

    private IEnumerable<ModProblem> LoadFailureProblems() =>
        _loadFailures?.Failures.Select(failure => new ModProblem(
            ModProblemKind.LoadFailed,
            [failure.Folder],
            _mods.FirstOrDefault(mod => IsSameFolder(mod.Folder, failure.Folder))?.UniqueModName,
            Detail: failure.Reason,
            LoggedAt: _loadFailures.LoggedAt)) ?? [];

    private ModRowViewModel CreateRow(InstalledMod mod) =>
        new(
            mod,
            _formatter.FormatTitle(mod),
            _formatter.FormatSource(mod.Source),
            _thumbnails.Load(mod.ThumbnailPath, ThumbnailWidth),
            this);

    private void UpdateLoadState(ModRowViewModel row)
    {
        var status = _statusResolver.Resolve(row.Mod, _loadOrder);
        bool? enabled = null;
        int? position = null;
        if (_loadOrder is not null && row.Mod.UniqueModName is { } name)
        {
            enabled = !_loadOrder.Disabled.Contains(name, StringComparer.Ordinal);
            var index = IndexOf(_loadOrder.Order, name);
            position = index < 0 ? null : index + 1;
        }

        row.SetLoadState(enabled, position, status, _formatter.FormatStatus(status));
    }

    private void UpdateLoadFailure(ModRowViewModel row)
    {
        var failure = _loadFailures?.Failures.FirstOrDefault(item => IsSameFolder(item.Folder, row.Folder));
        row.SetLoadFailure(failure is null ? null : _formatter.FormatLoadFailure(failure, _loadFailures!.LoggedAt));
    }

    // Load position first; then mods missing from the load order; then folders without a manifest. Ties keep the
    // scan's folder-name order.
    private List<ModRowViewModel> InDisplayOrder(IEnumerable<ModRowViewModel> rows)
    {
        var folderIndex = _mods.Select((mod, index) => (mod.Folder, index))
            .ToDictionary(item => item.Folder, item => item.index, StringComparer.Ordinal);
        return
        [
            .. rows
                .OrderBy(row => row.LoadPosition is not null ? 0 : row.Mod.UniqueModName is not null ? 1 : 2)
                .ThenBy(row => row.LoadPosition ?? 0)
                .ThenBy(row => folderIndex.GetValueOrDefault(row.Folder)),
        ];
    }

    private ModProblemViewModel CreateProblem(ModProblem problem)
    {
        IReadOnlyList<KeepOneOptionViewModel> options = problem.Kind == ModProblemKind.DuplicateUniqueModName
            ? [.. problem.Folders.Select(folder =>
                new KeepOneOptionViewModel(folder, new AsyncRelayCommand(() => KeepAsync(problem, folder))))]
            : [];
        return new ModProblemViewModel(problem, _formatter.FormatProblem(problem), options);
    }

    private void ClearMods()
    {
        SelectedMod = null;
        SelectedMods.Clear();
        foreach (var row in Mods)
        {
            row.Dispose();
        }

        Mods.Clear();
    }

    private static bool IsSameFolder(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private static int IndexOf(IReadOnlyList<string> order, string name)
    {
        for (var index = 0; index < order.Count; index++)
        {
            if (string.Equals(order[index], name, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}