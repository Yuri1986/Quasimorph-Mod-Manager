using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.ViewModels;
using QMM.App.Queue.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Exceptions;

namespace QMM.App.Queue.ViewModels;

/// <summary>
/// The download queue panel in the main window (spec "Download queue"): each entry with its badge, Remove from the
/// context menu, double-click to open the item's page, "Clear", "Download queue", and Add by ID/URL. The badges follow
/// the library, so a mod installed or refreshed elsewhere shows as Installed. Register it as a singleton (shared
/// state, used by the Mods menu and the panel, and it subscribes to the queue and the library).
/// </summary>
public sealed partial class DownloadQueueViewModel : ObservableObject, IDisposable
{
    /// <summary>
    /// The title of the error shown when an item's page can't be opened.
    /// </summary>
    public const string OpenPageErrorTitle = "Can't open the page";

    private readonly IDownloadQueue _queue;
    private readonly IAddToQueueWorkflow _addWorkflow;
    private readonly IDownloadQueueWorkflow _downloadWorkflow;
    private readonly IQueueStatusResolver _statuses;
    private readonly LibraryViewModel _library;
    private readonly IShellLauncher _shell;
    private readonly IDialogService _dialogs;
    private readonly IStatusNotes _notes;
    private readonly IUiDispatcher _dispatcher;
    private bool _rebuildPending;

    public DownloadQueueViewModel(
        IDownloadQueue queue,
        IAddToQueueWorkflow addWorkflow,
        IDownloadQueueWorkflow downloadWorkflow,
        IQueueStatusResolver statuses,
        LibraryViewModel library,
        IShellLauncher shell,
        IDialogService dialogs,
        IStatusNotes notes,
        IUiDispatcher dispatcher)
    {
        _queue = queue;
        _addWorkflow = addWorkflow;
        _downloadWorkflow = downloadWorkflow;
        _statuses = statuses;
        _library = library;
        _shell = shell;
        _dialogs = dialogs;
        _notes = notes;
        _dispatcher = dispatcher;

        AddByIdCommand = new AsyncRelayCommand(AddByIdAsync, () => !IsBusy);
        DownloadCommand = new AsyncRelayCommand(DownloadAsync, () => !IsBusy);
        ClearCommand = new AsyncRelayCommand(ClearAsync, () => !IsBusy && Entries.Count > 0);
        RemoveCommand = new AsyncRelayCommand<QueueEntryViewModel>(RemoveAsync, _ => !IsBusy);
        OpenPageCommand = new AsyncRelayCommand<QueueEntryViewModel>(OpenPageAsync);

        _queue.Changed += OnQueueChanged;
        _library.Mods.CollectionChanged += OnLibraryChanged;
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
    /// The current step while the queue downloads.
    /// </summary>
    [ObservableProperty]
    public partial string? Progress { get; private set; }

    /// <summary>
    /// Whether an add or a download is running.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddByIdCommand), nameof(DownloadCommand), nameof(ClearCommand), nameof(RemoveCommand))]
    public partial bool IsBusy { get; private set; }

    /// <summary>
    /// Whether <see cref="Notice" /> is shown.
    /// </summary>
    public bool HasNotice => !string.IsNullOrEmpty(Notice);

    /// <summary>
    /// Whether the queue is empty (the panel then shows a hint).
    /// </summary>
    public bool IsEmpty => Entries.Count == 0;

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
    /// Removes every entry.
    /// </summary>
    public IAsyncRelayCommand ClearCommand { get; }

    /// <summary>
    /// Removes one entry (context menu).
    /// </summary>
    public IAsyncRelayCommand<QueueEntryViewModel> RemoveCommand { get; }

    /// <summary>
    /// Opens an entry's Workshop page in the system browser (double-click; the Workshop browser replaces it with F19).
    /// </summary>
    public IAsyncRelayCommand<QueueEntryViewModel> OpenPageCommand { get; }

    /// <summary>
    /// Reads <c>queue.json</c> and shows its entries; a problem with the file becomes a status-bar note.
    /// </summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await _queue.LoadAsync(cancellationToken);
        if (_queue.Problem is { } problem)
        {
            _notes.Add(problem);
        }

        Rebuild();
    }

    private static Uri GitHubPage(GitHubModSource source) =>
        new($"https://github.com/{Uri.EscapeDataString(source.Owner)}/{Uri.EscapeDataString(source.Repo)}/releases"
            + (source.Pinned ? $"/tag/{string.Join('/', source.Tag.Split('/').Select(Uri.EscapeDataString))}" : string.Empty));

    private static Uri WorkshopPage(ulong id) =>
        new(string.Create(CultureInfo.InvariantCulture, $"https://steamcommunity.com/sharedfiles/filedetails/?id={id}"));

    /// <inheritdoc />
    public void Dispose()
    {
        _queue.Changed -= OnQueueChanged;
        _library.Mods.CollectionChanged -= OnLibraryChanged;
    }

    private async Task AddByIdAsync()
    {
        IsBusy = true;
        try
        {
            if (await _addWorkflow.AddAsync() is { } notice)
            {
                Notice = notice;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DownloadAsync()
    {
        IsBusy = true;
        try
        {
            var result = await _downloadWorkflow.RunAsync(new DispatchedProgress(this));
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
                await _library.RefreshCommand.ExecuteAsync(null);
            }
        }
        finally
        {
            Progress = null;
            IsBusy = false;
        }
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
        var page = entry?.Entry.Source switch
        {
            GitHubModSource gitHub => GitHubPage(gitHub),
            WorkshopModSource workshop => WorkshopPage(workshop.WorkshopId),
            _ => null,
        };
        if (page is null)
        {
            return;
        }

        try
        {
            await _shell.OpenUrlAsync(page, CancellationToken.None);
        }
        catch (ShellLaunchException exception)
        {
            await _dialogs.ShowErrorAsync(OpenPageErrorTitle, exception.Message, ["Close"]);
        }
    }

    private void OnQueueChanged(object? sender, EventArgs e) => ScheduleRebuild();

    private void OnLibraryChanged(object? sender, NotifyCollectionChangedEventArgs e) => ScheduleRebuild();

    // A library refresh replaces every row one by one; the rebuild runs once after them.
    private void ScheduleRebuild()
    {
        if (_rebuildPending)
        {
            return;
        }

        _rebuildPending = true;
        _dispatcher.Post(Rebuild);
    }

    private void Rebuild()
    {
        _rebuildPending = false;
        var mods = _library.Mods.Select(row => row.Mod).ToList();
        var selected = SelectedEntry?.Entry.Key;
        Entries.Clear();
        foreach (var entry in _queue.Entries)
        {
            Entries.Add(new QueueEntryViewModel(entry, _statuses.Resolve(entry, mods), RemoveCommand, OpenPageCommand));
        }

        SelectedEntry = Entries.FirstOrDefault(row => row.Entry.Key == selected);
        OnPropertyChanged(nameof(IsEmpty));
        ClearCommand.NotifyCanExecuteChanged();
    }

    // Reports the runner's steps on the UI thread.
    private sealed class DispatchedProgress(DownloadQueueViewModel owner) : IProgress<string>
    {
        public void Report(string value) => owner._dispatcher.Post(() => owner.Progress = value);
    }
}