using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Library.Abstractions;
using QMM.App.ModUpdates.Abstractions;
using QMM.App.Queue.Abstractions;
using QMM.App.Queue.Models;
using QMM.App.Shell.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.App.Threading.Services;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Abstractions;

namespace QMM.App.Queue.ViewModels;

/// <summary>
/// The download queue panel in the main window (spec "Download queue"): each entry with its badge, Remove from the
/// context menu or ×, double-click to open the item's page in the Workshop browser, "Clear", "Download and install",
/// "Stop" while a run is in progress, and Add by link or ID. The badges follow
/// the library, so a mod installed or refreshed elsewhere shows as Installed. Register it as a singleton (shared
/// state, used by the Mods menu and the panel, and it subscribes to the queue and the library).
/// </summary>
public sealed partial class DownloadQueueViewModel : ObservableObject, IDisposable
{
    /// <summary>
    /// The title of the error shown when an item's page can't be opened.
    /// </summary>
    public const string OpenPageErrorTitle = "Can't open " + IPageOpener.UnnamedPageDescription;

    /// <summary>
    /// The notice after the user stopped a queue run.
    /// </summary>
    public const string StoppedNotice = "Download queue stopped. The mods it didn't finish stay in the queue.";

    private readonly IDownloadQueue _queue;
    private readonly IAddToQueueWorkflow _addWorkflow;
    private readonly IDownloadQueueWorkflow _downloadWorkflow;
    private readonly IQueueStatusResolver _statuses;
    private readonly ILibraryState _library;
    private readonly ILibraryCommands _libraryCommands;
    private readonly IWorkshopBrowserOpener _browser;
    private readonly IStatusNotes _notes;
    private readonly IUiDispatcher _dispatcher;
    private readonly IPageOpener _pages;
    private readonly IModPageLinks _pageLinks;
    private readonly IRequiredItemsCheck _requiredItems;
    // 1 while a rebuild is posted; set from the queue's Changed event, which may arrive on any thread.
    private int _rebuildPending;
    // The queue's problem shown as a status-bar note; changed on the UI thread only.
    private string? _shownProblem;
    // The running queue run's cancellation, owned by DownloadAsync: created when the run starts, cancelled by Stop,
    // disposed when the run ends.
    private CancellationTokenSource? _runCancellation;

    public DownloadQueueViewModel(
        IDownloadQueue queue,
        IAddToQueueWorkflow addWorkflow,
        IDownloadQueueWorkflow downloadWorkflow,
        IQueueStatusResolver statuses,
        ILibraryState library,
        ILibraryCommands libraryCommands,
        IWorkshopBrowserOpener browser,
        IStatusNotes notes,
        IUiDispatcher dispatcher,
        IPageOpener pages,
        IModPageLinks pageLinks,
        IUpdateStripTiles updates,
        IRequiredItemsCheck requiredItems)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(addWorkflow);
        ArgumentNullException.ThrowIfNull(downloadWorkflow);
        ArgumentNullException.ThrowIfNull(statuses);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(libraryCommands);
        ArgumentNullException.ThrowIfNull(browser);
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(pageLinks);
        ArgumentNullException.ThrowIfNull(updates);
        ArgumentNullException.ThrowIfNull(requiredItems);
        _queue = queue;
        _addWorkflow = addWorkflow;
        _downloadWorkflow = downloadWorkflow;
        _statuses = statuses;
        _library = library;
        _libraryCommands = libraryCommands;
        _browser = browser;
        _notes = notes;
        _dispatcher = dispatcher;
        _pages = pages;
        _pageLinks = pageLinks;
        Updates = updates;
        updates.PropertyChanged += OnUpdatesChanged;
        _requiredItems = requiredItems;

        ToggleStripCommand = new RelayCommand(() => IsStripHidden = !IsStripHidden);
        AddByIdCommand = new AsyncRelayCommand(AddByIdAsync, () => !IsBusy);
        DownloadCommand = new AsyncRelayCommand(DownloadAsync, () => !IsBusy);
        StopCommand = new RelayCommand(Stop, () => IsRunning && !IsStopping);
        ClearCommand = new AsyncRelayCommand(ClearAsync, () => !IsBusy && Entries.Count > 0);
        RemoveCommand = new AsyncRelayCommand<QueueEntryViewModel>(RemoveAsync, _ => !IsBusy);
        OpenPageCommand = new AsyncRelayCommand<QueueEntryViewModel>(OpenPageAsync);

        _queue.Changed += OnQueueChanged;
        _library.ModsChanged += OnLibraryChanged;
        _statuses.Changed += OnStatusesChanged;
    }

    /// <summary>
    /// The queued items, oldest first.
    /// </summary>
    public ObservableCollection<QueueEntryViewModel> Entries { get; } = [];

    /// <summary>
    /// The selected entry (double-click opens its page).
    /// </summary>
    [ObservableProperty]
    public partial QueueEntryViewModel? SelectedEntry { get; set; }

    /// <summary>
    /// A short notice about the last action (what was added, what was already queued, what was installed).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial string? Notice { get; private set; }

    /// <summary>
    /// The current step while the queue downloads, with the time since it started ("Starting SteamCMD · 0:42").
    /// </summary>
    [ObservableProperty]
    public partial string? Progress { get; private set; }

    /// <summary>
    /// Whether an add or a download is running.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddByIdCommand), nameof(DownloadCommand), nameof(ClearCommand), nameof(RemoveCommand))]
    [NotifyPropertyChangedFor(nameof(IsShown), nameof(IsQueueShown), nameof(IsStripVisible), nameof(Summary))]
    public partial bool IsBusy { get; private set; }

    /// <summary>
    /// Whether a queue run ("Download and install") is downloading and installing, so the panel shows Stop. It ends
    /// when the workflow returns, before the final library scan, which can't be stopped.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    public partial bool IsRunning { get; private set; }

    /// <summary>
    /// Whether Stop was clicked and the run is still ending; Stop is disabled meanwhile.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    public partial bool IsStopping { get; private set; }

    /// <summary>
    /// Whether <see cref="Notice" /> is shown.
    /// </summary>
    public bool HasNotice => !string.IsNullOrEmpty(Notice);

    /// <summary>
    /// Whether the queue is empty (the panel then shows a hint).
    /// </summary>
    public bool IsEmpty => Entries.Count == 0;

    /// <summary>
    /// Whether the main window shows the download strip: only while something is queued, downloading or updating.
    /// </summary>
    public bool IsShown => IsQueueShown || Updates.HasTiles;

    /// <summary>
    /// Whether the user hid the strip with the status bar's Downloads button. Reset when the downloads end, so the
    /// strip shows again next time.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStripVisible))]
    public partial bool IsStripHidden { get; private set; }

    /// <summary>
    /// Whether the main window shows the strip: <see cref="IsShown" /> and not hidden by the user.
    /// </summary>
    public bool IsStripVisible => IsShown && !IsStripHidden;

    /// <summary>
    /// Whether mods are being downloaded (the queue or updates), so the status bar shows the Downloads button.
    /// </summary>
    public bool IsDownloading => IsBusy || Updates.HasTiles;

    /// <summary>
    /// The status bar's Downloads button: hides or shows the strip.
    /// </summary>
    public IRelayCommand ToggleStripCommand { get; }

    /// <summary>
    /// Whether the strip shows the queue part: while something is queued or downloading.
    /// </summary>
    public bool IsQueueShown => !IsEmpty || IsBusy;

    /// <summary>
    /// The mods being updated, shown as tiles above the queue.
    /// </summary>
    public IUpdateStripTiles Updates { get; }

    /// <summary>
    /// The docked queue's count: "n queued", or nothing when empty.
    /// </summary>
    public string QueuedCountText => IsEmpty ? string.Empty : string.Create(CultureInfo.CurrentCulture, $"{Entries.Count} queued");

    /// <summary>
    /// The strip's header text: how many entries, and when the strip hides.
    /// </summary>
    public string Summary => string.Create(
        CultureInfo.CurrentCulture,
        $"{Entries.Count} {(Entries.Count == 1 ? "item" : "items")} · {(IsBusy ? "working, hides when done" : "hides when empty")}");

    /// <summary>
    /// Mods → Add by ID/URL, and the panel's button (the Add from Workshop operation).
    /// </summary>
    public IAsyncRelayCommand AddByIdCommand { get; }

    /// <summary>
    /// Mods → Download queue, and the panel's button (the Download queue operation). It stays available with an empty
    /// queue, so the guard still explains a missing setting.
    /// </summary>
    public IAsyncRelayCommand DownloadCommand { get; }

    /// <summary>
    /// The panel's Stop button: cancels the running queue run once. The entries it didn't finish stay queued, and what
    /// it did before the stop is summarized under "Download queue stopped" (spec "Download queue", Running).
    /// </summary>
    public IRelayCommand StopCommand { get; }

    /// <summary>
    /// Removes every entry.
    /// </summary>
    public IAsyncRelayCommand ClearCommand { get; }

    /// <summary>
    /// Removes one entry (context menu).
    /// </summary>
    public IAsyncRelayCommand<QueueEntryViewModel> RemoveCommand { get; }

    /// <summary>
    /// Opens an entry's Workshop page in the Workshop browser (double-click, and the context menu).
    /// </summary>
    public IAsyncRelayCommand<QueueEntryViewModel> OpenPageCommand { get; }

    /// <summary>
    /// Reads <c>queue.json</c> and shows its entries; a problem with the file becomes a status-bar note (see
    /// <see cref="ShowProblem" />).
    /// </summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await _queue.LoadAsync(cancellationToken);
        Rebuild();
    }

    // The queue's problem (a file it couldn't use, or a failed save) is one status-bar note, replaced when it changes.
    private void ShowProblem()
    {
        var problem = _queue.Problem;
        if (problem == _shownProblem)
        {
            return;
        }

        if (_shownProblem is not null)
        {
            _notes.Remove(_shownProblem);
        }

        if (problem is not null)
        {
            _notes.Add(problem);
        }

        _shownProblem = problem;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _queue.Changed -= OnQueueChanged;
        _library.ModsChanged -= OnLibraryChanged;
        _statuses.Changed -= OnStatusesChanged;
        Updates.PropertyChanged -= OnUpdatesChanged;
    }

    private async Task AddByIdAsync()
    {
        AddToQueueResult? result;
        IsBusy = true;
        try
        {
            result = await _addWorkflow.AddAsync();
            if (result is not null)
            {
                Notice = result.Notice;
                if (await _requiredItems.CheckAsync(result.AddedWorkshopEntries) is { Length: > 0 } required)
                {
                    Notice = string.IsNullOrEmpty(Notice) ? required : $"{Notice} {required}";
                }
            }
        }
        finally
        {
            IsBusy = false;
        }

        if (result is { DownloadNow: true })
        {
            await DownloadAsync();
        }
    }

    private async Task DownloadAsync()
    {
        using var cancellation = new CancellationTokenSource();
        _runCancellation = cancellation;
        IsBusy = true;
        IsRunning = true;
        try
        {
            var result = await _downloadWorkflow.RunAsync(
                new DispatchedProgress<string>(_dispatcher, value => Progress = value),
                cancellation.Token);

            // The run's work is over: nothing observes its token any more, so Stop goes while the panel finishes up.
            EndStoppablePart();
            if (result is null)
            {
                return;
            }

            Notice = result.Installed.Count + result.Failures.Count + result.Cancelled.Count == 0
                ? "The queue has nothing to download."
                : result.Failures.Count == 0
                ? $"Installed {result.Installed.Count} mods."
                : $"Installed {result.Installed.Count} mods; {result.Failures.Count} failed and stay in the queue.";
            if (result.Installed.Count > 0)
            {
                await _libraryCommands.RefreshAsync();
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // The user's Stop ends the command here: the workflow has already shown what the run did before it, and
            // mods it installed before the stop are scanned in.
            Notice = StoppedNotice;
            await _libraryCommands.RefreshAsync();
        }
        finally
        {
            _runCancellation = null;
            Progress = null;
            IsStopping = false;
            IsRunning = false;
            IsBusy = false;
        }
    }

    // The part of a run that Stop can cancel has ended (the workflow returned); the final rescan can't be stopped.
    private void EndStoppablePart()
    {
        _runCancellation = null;
        IsRunning = false;
    }

    // Stop: cancels the running run once; the button stays disabled until the run has ended.
    private void Stop()
    {
        if (_runCancellation is not { } cancellation)
        {
            return;
        }

        IsStopping = true;
        cancellation.Cancel();
    }

    private async Task ClearAsync()
    {
        await _queue.ClearAsync();
        Notice = null;
    }

    private async Task RemoveAsync(QueueEntryViewModel? entry)
    {
        if (entry is not null)
        {
            await _queue.RemoveAsync([entry.Entry.Key]);
        }
    }

    private async Task OpenPageAsync(QueueEntryViewModel? entry)
    {
        switch (entry?.Entry.Source)
        {
            case WorkshopModSource workshop:
                _browser.ShowItem(workshop.WorkshopId);
                break;
            case GitHubModSource gitHub:
                // GitHub pages open in the system browser; the Workshop browser only shows steamcommunity.com.
                await _pages.OpenAsync(_pageLinks.GitHubReleasesPage(gitHub), IPageOpener.UnnamedPageDescription);
                break;
            default:
                break;
        }
    }

    private void OnQueueChanged(object? sender, EventArgs e) => ScheduleRebuild();

    // An entry started or stopped downloading.
    private void OnStatusesChanged(object? sender, EventArgs e) => ScheduleRebuild();

    private void OnUpdatesChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IUpdateStripTiles.HasTiles))
        {
            OnPropertyChanged(nameof(IsShown));
            OnDownloadingChanged();
        }
    }

    private void OnLibraryChanged(object? sender, NotifyCollectionChangedEventArgs e) => ScheduleRebuild();

    // A library refresh replaces every row one by one; the rebuild runs once after them.
    private void ScheduleRebuild()
    {
        if (Interlocked.Exchange(ref _rebuildPending, 1) == 1)
        {
            return;
        }

        _dispatcher.Post(Rebuild);
    }

    private void Rebuild()
    {
        Volatile.Write(ref _rebuildPending, 0);
        var mods = _library.InstalledMods;
        ShowProblem();
        var selected = SelectedEntry?.Entry.Key;
        Entries.Clear();
        foreach (var entry in _queue.Entries)
        {
            Entries.Add(new QueueEntryViewModel(entry, _statuses.Resolve(entry, mods), RemoveCommand, OpenPageCommand));
        }

        SelectedEntry = Entries.FirstOrDefault(row => row.Entry.Key == selected);
        RaiseStripState();
        ClearCommand.NotifyCanExecuteChanged();
    }

    // Everything the panel and the strip show that depends on the queue's entries.
    private void RaiseStripState()
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsShown));
        OnPropertyChanged(nameof(IsQueueShown));
        OnPropertyChanged(nameof(IsStripVisible));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(QueuedCountText));
    }

    partial void OnIsBusyChanged(bool value) => OnDownloadingChanged();

    private void OnDownloadingChanged()
    {
        OnPropertyChanged(nameof(IsDownloading));
        OnPropertyChanged(nameof(IsStripVisible));
        if (!IsDownloading)
        {
            IsStripHidden = false;
        }
    }
}