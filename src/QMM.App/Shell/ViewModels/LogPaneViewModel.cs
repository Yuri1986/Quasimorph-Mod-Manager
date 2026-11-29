using System.Collections.ObjectModel;

using QMM.App.Threading.Abstractions;
using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;
using QMM.Core.Logging.Services;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The log pane: the recent entries of the log feed, updated live on the UI thread. Register it as a singleton
/// (it holds a subscription to the feed and is disposable).
/// </summary>
public sealed class LogPaneViewModel : IDisposable
{
    private readonly ILogFeed _feed;
    private readonly IUiDispatcher _dispatcher;
    private readonly ObservableCollection<LogEntryViewModel> _entries;

    public LogPaneViewModel(ILogFeed feed, IUiDispatcher dispatcher)
    {
        _feed = feed;
        _dispatcher = dispatcher;

        // An entry logged between the snapshot and the subscription is missing from the pane; it is still in the file.
        _entries = [.. feed.GetRecent().Select(entry => new LogEntryViewModel(entry))];
        Entries = new ReadOnlyObservableCollection<LogEntryViewModel>(_entries);
        _feed.EntryAdded += OnEntryAdded;
    }

    /// <summary>
    /// The entries shown, oldest first, at most <see cref="LogFeed.Capacity" />.
    /// </summary>
    public ReadOnlyObservableCollection<LogEntryViewModel> Entries { get; }

    /// <inheritdoc />
    public void Dispose() => _feed.EntryAdded -= OnEntryAdded;

    private void OnEntryAdded(object? sender, LogFeedEntry entry) => _dispatcher.Post(() =>
    {
        _entries.Add(new LogEntryViewModel(entry));
        while (_entries.Count > LogFeed.Capacity)
        {
            _entries.RemoveAt(0);
        }
    });
}