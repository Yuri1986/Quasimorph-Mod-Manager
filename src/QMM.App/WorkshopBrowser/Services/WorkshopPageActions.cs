using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.App.Shell.Abstractions;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.Queue.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopPageActions" /> over <see cref="IWorkshopPageMessageHandler" />, its own
/// <see cref="IWorkshopAddQueue" />, the download queue and <see cref="IPageOpener" />. State that belongs to one
/// browser (the pages' required items and the closes), so it is transient; it owns nothing to dispose (the browser
/// unsubscribes from <see cref="IsBusyChanged" />).
/// </summary>
public sealed class WorkshopPageActions : IWorkshopPageActions
{
    private readonly IWorkshopPageMessageHandler _messages;
    private readonly IWorkshopAddQueue _adds;
    private readonly IDownloadQueue _queue;
    private readonly IPageOpener _pages;
    private readonly ILogger<WorkshopPageActions> _logger;

    // The required items of the pages seen since the window opened; Forget drops them.
    private Dictionary<ulong, IReadOnlyList<WorkshopRequiredItem>> _required = [];

    // Counts the closes, so an Add that finishes after its window closed doesn't leave its notice for the next window.
    private int _closes;

    public WorkshopPageActions(
        IWorkshopPageMessageHandler messages,
        IWorkshopAddQueue adds,
        IDownloadQueue queue,
        IPageOpener pages,
        ILogger<WorkshopPageActions> logger)
    {
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(adds);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(logger);
        _messages = messages;
        _adds = adds;
        _queue = queue;
        _pages = pages;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? IsBusyChanged
    {
        add => _adds.IsBusyChanged += value;
        remove => _adds.IsBusyChanged -= value;
    }

    /// <inheritdoc />
    public bool IsBusy => _adds.IsBusy;

    /// <inheritdoc />
    public void Handle(string? body, IWorkshopBrowserPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        _messages.Handle(body, new PageMessageSink(this, page));
    }

    /// <inheritdoc />
    // The toolbar and the page's "Add" badges and banner, one at a time in the order they came (IWorkshopAddQueue).
    public Task AddAsync(ulong id, Uri? url, IWorkshopBrowserPage page)
    {
        ArgumentNullException.ThrowIfNull(page);

        // Captured now: an Add still waiting or running when the window closes keeps the pages' lists it came with,
        // and its notice would greet the next window.
        var closes = _closes;
        return _adds.AddAsync(
            id,
            url,
            _required,
            notice =>
            {
                if (closes == _closes)
                {
                    page.ShowNotice(notice);
                }
            });
    }

    /// <inheritdoc />
    public void OpenExternally(Uri uri, IWorkshopBrowserPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        Observe(OpenExternallyAsync(uri, page), "open a page in the system browser");
    }

    /// <inheritdoc />
    public void Forget()
    {
        // A new dictionary rather than Clear: an Add that came in before the close captured the old one and keeps using
        // it (AddAsync), while the next window's pages fill the new one.
        _required = [];
        _closes++;
    }

    // The page's "– Queued" badge: takes the item off the queue.
    private async Task RemoveItemAsync(ulong id, IWorkshopBrowserPage page)
    {
        var keys = _queue.Entries.Where(entry => entry.WorkshopId == id).Select(entry => entry.Key).ToList();
        if (keys.Count == 0)
        {
            return;
        }

        await _queue.RemoveAsync(keys);
        page.ShowNotice(string.Create(CultureInfo.InvariantCulture, $"Removed Workshop item {id} from the queue."));
    }

    // Page events can't await their work; this awaits it, so a failure is logged here instead of going unobserved.
    private async void Observe(Task task, string action)
    {
        try
        {
            await task;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The Workshop browser couldn't {Action}", action);
        }
    }

    private async Task OpenExternallyAsync(Uri uri, IWorkshopBrowserPage page)
    {
        if (await _pages.TryOpenAsync(uri) is { } error)
        {
            page.ShowNotice($"Couldn't open {uri} in your web browser: {error}");
            return;
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Opened {Url} in the system browser", uri);
        }

        page.ShowNotice($"Opened {uri.Host} in your web browser; only steamcommunity.com opens here.");
    }

    // The page messages' side of the actions, for one message; private, so the public surface stays the browser's.
    private sealed class PageMessageSink : IWorkshopPageMessageSink
    {
        private readonly WorkshopPageActions _owner;
        private readonly IWorkshopBrowserPage _page;

        public PageMessageSink(WorkshopPageActions owner, IWorkshopBrowserPage page)
        {
            ArgumentNullException.ThrowIfNull(owner);
            ArgumentNullException.ThrowIfNull(page);
            _owner = owner;
            _page = page;
        }

        public void ShowPage(Uri url) => _page.ShowPage(url);

        public void Add(ulong id, Uri? page) =>
            _owner.Observe(_owner.AddAsync(id, page, _page), "add a Workshop item to the queue");

        public void Remove(ulong id) =>
            _owner.Observe(_owner.RemoveItemAsync(id, _page), "remove a Workshop item from the queue");

        public void RememberRequired(ulong id, IReadOnlyList<WorkshopRequiredItem> items) => _owner._required[id] = items;
    }
}