using System.Collections.ObjectModel;
using System.Globalization;
using System.IO.Abstractions;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Shell.Abstractions;
using QMM.App.Shell.Models;
using QMM.App.Threading.Abstractions;
using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;
using QMM.Core.Logging.Services;
using QMM.Core.Time.Abstractions;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The log drawer: the recent entries of the log feed, newest first, updated live on the UI thread, with level
/// filters, Copy and Export to file (both write the filtered entries, oldest first, as plain text). Register it as a
/// singleton (it holds a subscription to the feed and is disposable).
/// </summary>
public sealed partial class LogPaneViewModel : ObservableObject, IDisposable
{
    private static readonly FilePickerFilter[] ExportFilters =
    [
        new("Text file", ["*.txt"]),
        new("All files", ["*"]),
    ];

    private readonly ILogFeed _feed;
    private readonly IUiDispatcher _dispatcher;
    private readonly IClipboardService _clipboard;
    private readonly IFilePickerService _picker;
    private readonly IFileSystem _fileSystem;
    private readonly IDialogService _dialogs;
    private readonly ILogSession _logSession;
    private readonly IFolderOpener _folders;
    private readonly IClock _clock;

    // Oldest first, like the feed.
    private readonly List<LogEntryViewModel> _all;
    private readonly ObservableCollection<LogEntryViewModel> _shown = [];


    public LogPaneViewModel(
        ILogFeed feed,
        IUiDispatcher dispatcher,
        IClipboardService clipboard,
        IFilePickerService picker,
        IFileSystem fileSystem,
        IDialogService dialogs,
        ILogSession logSession,
        IFolderOpener folders,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(feed);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(clipboard);
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logSession);
        ArgumentNullException.ThrowIfNull(folders);
        ArgumentNullException.ThrowIfNull(clock);
        _feed = feed;
        _dispatcher = dispatcher;
        _clipboard = clipboard;
        _picker = picker;
        _fileSystem = fileSystem;
        _dialogs = dialogs;
        _logSession = logSession;
        _folders = folders;
        _clock = clock;

        // An entry logged between the snapshot and the subscription is missing from the pane; it is still in the file.
        _all = [.. feed.GetRecent().Select(entry => new LogEntryViewModel(entry))];
        ProblemCount = _all.Count(IsProblem);
        Entries = new ReadOnlyObservableCollection<LogEntryViewModel>(_shown);
        Filters = [.. Enum.GetValues<LogFilter>().Select(filter => new LogFilterOptionViewModel(filter, this))];
        CopyCommand = new AsyncRelayCommand(CopyAsync);
        ExportCommand = new AsyncRelayCommand(ExportAsync);
        OpenLogFolderCommand = new AsyncRelayCommand(OpenLogFolderAsync);
        ToggleCommand = new RelayCommand(() => IsOpen = !IsOpen);
        CloseCommand = new RelayCommand(() => IsOpen = false);
        Refill();
        _feed.EntryAdded += OnEntryAdded;
    }

    /// <summary>
    /// Whether the drawer is open.
    /// </summary>
    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    /// <summary>
    /// The status bar's Log button: opens or closes the drawer.
    /// </summary>
    public IRelayCommand ToggleCommand { get; }

    /// <summary>
    /// The drawer's close button.
    /// </summary>
    public IRelayCommand CloseCommand { get; }

    /// <summary>
    /// Opens the folder this run logs to, or says why there is none.
    /// </summary>
    public IAsyncRelayCommand OpenLogFolderCommand { get; }

    /// <summary>
    /// The entries that pass the filter, newest first.
    /// </summary>
    public ReadOnlyObservableCollection<LogEntryViewModel> Entries { get; }

    /// <summary>
    /// The filter chips: All, Info, Warnings, Errors.
    /// </summary>
    public IReadOnlyList<LogFilterOptionViewModel> Filters { get; }

    /// <summary>
    /// The chosen filter.
    /// </summary>
    [ObservableProperty]
    public partial LogFilter Filter { get; set; }

    /// <summary>
    /// How many warnings and errors this run's entries hold, for the status bar's Log button.
    /// </summary>
    public int ProblemCount { get; private set; }

    /// <summary>
    /// Whether the status bar shows <see cref="ProblemCount" />: while there are problems and the drawer is closed.
    /// </summary>
    public bool ShowsProblemBadge => !IsOpen && ProblemCount > 0;

    /// <summary>
    /// Copies the filtered entries to the clipboard.
    /// </summary>
    public IAsyncRelayCommand CopyCommand { get; }

    /// <summary>
    /// Saves the filtered entries to a file the user picks.
    /// </summary>
    public IAsyncRelayCommand ExportCommand { get; }

    /// <summary>
    /// The filtered entries as plain text, oldest first, one line per entry plus exception lines.
    /// </summary>
    public string FilteredText() =>
        string.Join(Environment.NewLine, _all.Where(entry => entry.Matches(Filter)).Select(entry => entry.Text));

    /// <inheritdoc />
    public void Dispose() => _feed.EntryAdded -= OnEntryAdded;

    partial void OnIsOpenChanged(bool value) => OnPropertyChanged(nameof(ShowsProblemBadge));

    partial void OnFilterChanged(LogFilter value)
    {
        Refill();
        foreach (var option in Filters)
        {
            option.Refresh();
        }
    }

    private void OnEntryAdded(object? sender, LogFeedEntry entry) => _dispatcher.Post(() =>
    {
        var row = new LogEntryViewModel(entry);
        _all.Add(row);
        ProblemCount += IsProblem(row) ? 1 : 0;
        if (row.Matches(Filter))
        {
            _shown.Insert(0, row);
        }

        while (_all.Count > LogFeedLimits.Capacity)
        {
            // Shown rows are newest first, so the oldest entry, when shown, is the last row.
            var oldest = _all[0];
            if (_shown.Count > 0 && ReferenceEquals(_shown[^1], oldest))
            {
                _shown.RemoveAt(_shown.Count - 1);
            }

            _all.RemoveAt(0);
            ProblemCount -= IsProblem(oldest) ? 1 : 0;
        }

        OnPropertyChanged(nameof(ProblemCount));
        OnPropertyChanged(nameof(ShowsProblemBadge));
    });

    private static bool IsProblem(LogEntryViewModel entry) => entry.IsWarning || entry.IsError;

    private void Refill()
    {
        _shown.Clear();
        for (var index = _all.Count - 1; index >= 0; index--)
        {
            if (_all[index].Matches(Filter))
            {
                _shown.Add(_all[index]);
            }
        }

        OnPropertyChanged(nameof(ProblemCount));
        OnPropertyChanged(nameof(ShowsProblemBadge));
    }

    private Task OpenLogFolderAsync()
    {
        var target = _logSession.Target;
        return target.Folder is { } folder
            ? _folders.OpenAsync(folder, "the log folder")
            : _dialogs.ShowMessageAsync(
                "Open log folder",
                $"This run doesn't write a log file. {target.Problem}".TrimEnd());
    }

    private async Task CopyAsync()
    {
        if (!await _clipboard.SetTextAsync(FilteredText()))
        {
            await _dialogs.ShowErrorAsync("Can't copy the log", "No clipboard is available.");
        }
    }

    private string ExportFileName() =>
        string.Create(CultureInfo.InvariantCulture, $"qmm-log-{_clock.UtcNow.ToLocalTime():yyyy-MM-dd}.txt");

    private async Task ExportAsync()
    {
        if (await _picker.SaveFileAsync("Export log", ExportFileName(), ExportFilters) is not { } path)
        {
            return;
        }

        try
        {
            await _fileSystem.File.WriteAllTextAsync(path, FilteredText() + Environment.NewLine);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await _dialogs.ShowErrorAsync("Can't export the log", exception.Message);
        }
    }
}