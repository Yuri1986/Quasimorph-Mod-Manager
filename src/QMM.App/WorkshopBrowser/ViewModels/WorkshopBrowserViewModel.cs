using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Queue.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Models;
using QMM.Core.Operations.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.Settings.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.ViewModels;

/// <summary>
/// The Workshop browser window (spec "Workshop browser"): the toolbar (Back, Forward, Reload, Home, address bar,
/// "Browse all", "Add to queue"), the navigation restriction to <c>steamcommunity.com</c>, page mode and item ID from
/// the URL (including History API changes), the page script's badges and messages (F20) with the Required items
/// offer, and the missing-engine explanation. The window calls <see cref="Open" />
/// and <see cref="Close" />; the web view exists only while it is open. Register it as a singleton (the window service
/// finds the open window by this instance, and it owns the web view, a disposable).
/// </summary>
public sealed partial class WorkshopBrowserViewModel : ObservableObject, IDisposable
{
    private readonly IWorkshopWebViewFactory _webViews;
    private readonly IWebViewEngineProbe _engineProbe;
    private readonly WebViewEnginePlatform _enginePlatform;
    private readonly IWorkshopPageClassifier _classifier;
    private readonly IWorkshopNavigationPolicy _policy;
    private readonly IWorkshopPageMessageParser _messages;
    private readonly IAddToQueueWorkflow _addWorkflow;
    private readonly IOperationGuard _guard;
    private readonly IPageOpener _pages;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly IWorkshopPageScriptHost _pageScript;
    private readonly IRequiredItemsCheck _requiredItems;
    private readonly IDownloadQueue _queue;
    private readonly IWorkshopAddresses _addresses;
    private readonly ILogger<WorkshopBrowserViewModel> _logger;
    private static readonly WorkshopPage NoPage = new(WorkshopPageMode.Other, null);

    // The required items of the pages seen since the window opened; Close forgets them.
    private Dictionary<ulong, IReadOnlyList<WorkshopRequiredItem>> _required = [];
    private Uri? _pending;

    // The Add that runs now and every Add waiting behind it, so a second badge clicked while the first is still
    // running (guard, Steam's details, required items) waits its turn instead of being lost.
    private Task _adds = Task.CompletedTask;
    private int _waitingAdds;

    // Counts the closes, so an Add that finishes after its window closed doesn't leave its notice for the next window.
    private int _closes;

    public WorkshopBrowserViewModel(
        IWorkshopWebViewFactory webViews,
        IWebViewEngineProbe engineProbe,
        WebViewEnginePlatform enginePlatform,
        IWorkshopPageClassifier classifier,
        IWorkshopNavigationPolicy policy,
        IWorkshopPageMessageParser messages,
        IAddToQueueWorkflow addWorkflow,
        IOperationGuard guard,
        IPageOpener pages,
        IOptionsMonitor<QmmSettings> settings,
        IWorkshopPageScriptHost pageScript,
        IRequiredItemsCheck requiredItems,
        IDownloadQueue queue,
        IWorkshopAddresses addresses,
        ILogger<WorkshopBrowserViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(webViews);
        ArgumentNullException.ThrowIfNull(engineProbe);
        ArgumentNullException.ThrowIfNull(enginePlatform);
        ArgumentNullException.ThrowIfNull(classifier);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(addWorkflow);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(pageScript);
        ArgumentNullException.ThrowIfNull(requiredItems);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(addresses);
        ArgumentNullException.ThrowIfNull(logger);
        _webViews = webViews;
        _engineProbe = engineProbe;
        _enginePlatform = enginePlatform;
        _classifier = classifier;
        _policy = policy;
        _messages = messages;
        _addWorkflow = addWorkflow;
        _guard = guard;
        _pages = pages;
        _settings = settings;
        _pageScript = pageScript;
        _requiredItems = requiredItems;
        _queue = queue;
        _addresses = addresses;
        _logger = logger;

        BackCommand = new RelayCommand(() => WebView?.GoBack(), () => CanGoBack);
        ForwardCommand = new RelayCommand(() => WebView?.GoForward(), () => CanGoForward);
        ReloadCommand = new RelayCommand(() => WebView?.Reload(), () => IsOpen);
        HomeCommand = new RelayCommand(() => Navigate(StartPage()), () => IsOpen);
        GoCommand = new RelayCommand(GoToAddress, () => IsOpen);
        AddToQueueCommand = new AsyncRelayCommand(AddToQueueAsync, () => IsOpen && !IsBusy && Page.ItemId is not null);
    }

    /// <summary>
    /// The web view while the window is open; the window shows its <see cref="IWorkshopWebView.View" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen))]
    [NotifyCanExecuteChangedFor(nameof(ReloadCommand), nameof(HomeCommand), nameof(GoCommand), nameof(AddToQueueCommand))]
    public partial IWorkshopWebView? WebView { get; private set; }

    /// <summary>
    /// The address bar's text: the current page, or what the user is typing.
    /// </summary>
    [ObservableProperty]
    public partial string Address { get; set; } = string.Empty;

    /// <summary>
    /// The page shown, as last reported by a completed navigation or the page's History API.
    /// </summary>
    [ObservableProperty]
    public partial Uri? CurrentUrl { get; private set; }

    /// <summary>
    /// The current page's mode and item ID.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddToQueueCommand))]
    public partial WorkshopPage Page { get; private set; } = NoPage;

    /// <summary>
    /// Whether Back has a page to go to.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BackCommand))]
    public partial bool CanGoBack { get; private set; }

    /// <summary>
    /// Whether Forward has a page to go to.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ForwardCommand))]
    public partial bool CanGoForward { get; private set; }

    /// <summary>
    /// A short notice under the toolbar: what "Add to queue" did, or what happened to a link that didn't load here.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial string? Notice { get; private set; }

    /// <summary>
    /// Whether "Add to queue" is running.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddToQueueCommand))]
    public partial bool IsBusy { get; private set; }

    /// <summary>
    /// Why the browser can't show pages (no web view engine) and what to install, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEngineMissing))]
    public partial string? EngineMissingMessage { get; private set; }

    /// <summary>
    /// Whether the web view is showing pages.
    /// </summary>
    public bool IsOpen => WebView is not null;

    /// <summary>
    /// Whether <see cref="Notice" /> is shown.
    /// </summary>
    public bool HasNotice => !string.IsNullOrEmpty(Notice);

    /// <summary>
    /// Whether the missing-engine explanation is shown instead of the web view.
    /// </summary>
    public bool IsEngineMissing => EngineMissingMessage is not null;

    /// <summary>
    /// The window's title.
    /// </summary>
    public static string Title => "Workshop browser";

    /// <summary>
    /// Goes back one page.
    /// </summary>
    public IRelayCommand BackCommand { get; }

    /// <summary>
    /// Goes forward one page.
    /// </summary>
    public IRelayCommand ForwardCommand { get; }

    /// <summary>
    /// Reloads the page.
    /// </summary>
    public IRelayCommand ReloadCommand { get; }

    /// <summary>
    /// Goes to the start page from the settings (the Quasimorph hub by default).
    /// </summary>
    public IRelayCommand HomeCommand { get; }

    /// <summary>
    /// Goes to the address typed in the address bar.
    /// </summary>
    public IRelayCommand GoCommand { get; }

    /// <summary>
    /// Queues the current page's item (spec "Toolbar Add to queue"): the Add from Workshop guard, then Steam's details
    /// and the app check through <see cref="IAddToQueueWorkflow" />, then the Required items offer when the page script
    /// reported them. Enabled whenever the current URL has an ID.
    /// </summary>
    public IAsyncRelayCommand AddToQueueCommand { get; }

    /// <summary>
    /// Called by the window when it opens: creates the web view and loads the requested page or the start page, or
    /// explains which engine to install when none is.
    /// </summary>
    public void Open()
    {
        if (WebView is not null)
        {
            return;
        }

        var engine = _engineProbe.Probe();
        if (!engine.IsAvailable)
        {
            _logger.LogWarning("The Workshop browser can't open: {Reason}", engine.Reason);
            EngineMissingMessage =
                $"The Workshop browser needs a web view engine, and none is installed ({engine.Reason}). "
                + $"{_enginePlatform.MissingEngineHint}{Environment.NewLine}{Environment.NewLine}"
                + "Adding mods by ID or URL keeps working (Mods → Add by ID/URL).";
            return;
        }

        EngineMissingMessage = null;
        var webView = _webViews.Create();
        webView.NavigationStarting += OnNavigationStarting;
        webView.NewWindowRequested += OnNewWindowRequested;
        webView.NavigationCompleted += OnNavigationCompleted;
        webView.MessageReceived += OnMessageReceived;
        _pageScript.Attach(webView);
        WebView = webView;
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Opened the Workshop browser with {Engine}", engine.Engine);
        }

        var target = _pending ?? StartPage();
        _pending = null;
        Navigate(target);
    }

    /// <summary>
    /// Called by the window when it closes: disposes the web view and forgets the page, the address and the notice, so
    /// the toolbar's Add can't queue the previous window's item. The queue and the profile stay.
    /// </summary>
    public void Close()
    {
        // A new dictionary rather than Clear: an Add that came in before the close captured the old one and keeps using
        // it (AddItemAsync), while the next window's pages fill the new one.
        _required = [];
        _closes++;
        if (WebView is not { } webView)
        {
            return;
        }

        webView.NavigationStarting -= OnNavigationStarting;
        webView.NewWindowRequested -= OnNewWindowRequested;
        webView.NavigationCompleted -= OnNavigationCompleted;
        webView.MessageReceived -= OnMessageReceived;
        _pageScript.Detach();
        webView.Dispose();
        WebView = null;
        CanGoBack = false;
        CanGoForward = false;
        CurrentUrl = null;
        Page = NoPage;
        Address = string.Empty;
        Notice = null;
    }

    /// <summary>
    /// Goes to Workshop item <paramref name="id" />'s page now, or when the window opens.
    /// </summary>
    public void ShowItem(ulong id)
    {
        var page = _addresses.DetailPage(id);
        if (WebView is null)
        {
            _pending = page;
        }
        else
        {
            Navigate(page);
        }
    }

    /// <inheritdoc />
    public void Dispose() => Close();

    private Uri StartPage() =>
        Uri.TryCreate(_settings.CurrentValue.WorkshopStartPage, UriKind.Absolute, out var page)
        && _policy.Decide(page) == NavigationDecision.Load
            ? page
            : WorkshopBrowserAddresses.BrowseAll;

    private void Navigate(Uri uri)
    {
        switch (_policy.Decide(uri))
        {
            case NavigationDecision.Load:
                Address = uri.AbsoluteUri;
                WebView?.Navigate(uri);
                break;
            case NavigationDecision.OpenExternally:
                Observe(OpenExternallyAsync(uri), "open a page in the system browser");
                break;
            default:
                Notice = $"QMM doesn't open {uri.Scheme}: addresses.";
                break;
        }
    }

    private void GoToAddress()
    {
        var text = Address.Trim();
        if (text.Length == 0)
        {
            return;
        }

        var withScheme = text.Contains("://", StringComparison.Ordinal) ? text : "https://" + text;
        if (Uri.TryCreate(withScheme, UriKind.Absolute, out var uri))
        {
            Navigate(uri);
        }
        else
        {
            Notice = $"{text} isn't a web address.";
        }
    }

    private Task AddToQueueAsync() =>
        Page.ItemId is { } id ? AddItemAsync(id, CurrentUrl) : Task.CompletedTask;

    // The toolbar and the page's "Add" badges and banner, one at a time in the order they came: guard, queue, then
    // offer the required items. Everything runs on the UI thread, so the chain needs no lock.
    private Task AddItemAsync(ulong id, Uri? url)
    {
        if (_waitingAdds > 0 && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Workshop item {WorkshopId} waits its turn behind {WaitingAdds} Add(s) from the Workshop browser",
                id,
                _waitingAdds);
        }

        _waitingAdds++;
        IsBusy = true;
        // Captured now: an Add still waiting or running when the window closes keeps the pages' lists it came with.
        var run = RunAfterAsync(_adds, id, url, _required, _closes);

        // The chain only orders the Adds: a failed one is the caller's to see, and the next one still runs.
        _adds = run;
        return run;
    }

    private async Task RunAfterAsync(
        Task previous,
        ulong id,
        Uri? url,
        Dictionary<ulong, IReadOnlyList<WorkshopRequiredItem>> required,
        int closes)
    {
        try
        {
            // Only waits for the previous Add: its failure was the previous caller's to see.
            await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
            await AddOneItemAsync(id, url, required, closes);
        }
        finally
        {
            _waitingAdds--;
            IsBusy = _waitingAdds > 0;
        }
    }

    private async Task AddOneItemAsync(
        ulong id,
        Uri? url,
        Dictionary<ulong, IReadOnlyList<WorkshopRequiredItem>> required,
        int closes)
    {
        if (await _guard.EnsureAsync(Operation.AddFromWorkshop) != GuardDecision.Proceed)
        {
            return;
        }

        var text = url?.AbsoluteUri ?? id.ToString(CultureInfo.InvariantCulture);
        var result = await _addWorkflow.AddInputsWithEntriesAsync([new ClassifiedInput(text, ModInputKind.Workshop, WorkshopId: id)]);
        var notice = result.Notice;

        // A page seen in this window gives the list; a tile's item or a collection's items are read over HTTP. An
        // item that was already queued is still offered its page's list.
        IReadOnlyList<QueueEntry> check = result.AddedWorkshopEntries.Count > 0
            ? result.AddedWorkshopEntries
            : required.ContainsKey(id) ? [.. _queue.Entries.Where(entry => entry.WorkshopId == id)] : [];
        if (await _requiredItems.CheckAsync(check, required) is { Length: > 0 } added)
        {
            notice = string.IsNullOrEmpty(notice) ? added : $"{notice} {added}";
        }

        // The window this Add came from closed meanwhile: its notice would greet the next window.
        if (closes == _closes)
        {
            Notice = notice;
        }
    }

    // The page's "– Queued" badge: takes the item off the queue.
    private async Task RemoveItemAsync(ulong id)
    {
        var keys = _queue.Entries.Where(entry => entry.WorkshopId == id).Select(entry => entry.Key).ToList();
        if (keys.Count == 0)
        {
            return;
        }

        await _queue.RemoveAsync(keys);
        Notice = string.Create(CultureInfo.InvariantCulture, $"Removed Workshop item {id} from the queue.");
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

    private async Task OpenExternallyAsync(Uri uri)
    {
        if (await _pages.TryOpenAsync(uri) is { } error)
        {
            Notice = $"Couldn't open {uri} in your web browser: {error}";
            return;
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Opened {Url} in the system browser", uri);
        }

        Notice = $"Opened {uri.Host} in your web browser; only steamcommunity.com opens here.";
    }

    private void SetCurrent(Uri uri)
    {
        CurrentUrl = uri;
        Address = uri.AbsoluteUri;
        Page = _classifier.Classify(uri);
        UpdateHistory();
    }

    private void UpdateHistory()
    {
        CanGoBack = WebView?.CanGoBack ?? false;
        CanGoForward = WebView?.CanGoForward ?? false;
    }

    private async Task WatchUrlAsync(IWorkshopWebView webView)
    {
        try
        {
            await webView.RunScriptAsync(WorkshopBrowserScripts.UrlWatcher);
        }
        catch (Exception exception) when (exception is InvalidOperationException or OperationCanceledException or System.Runtime.InteropServices.COMException)
        {
            // The page may already be gone; the next completed navigation runs the script again.
            _logger.LogDebug(exception, "The URL watcher script didn't run");
        }
    }

    private void OnNavigationStarting(object? sender, WorkshopNavigationRequestEventArgs e)
    {
        var decision = _policy.Decide(e.Uri);
        if (decision == NavigationDecision.Load)
        {
            return;
        }

        e.Cancel = true;
        if (decision == NavigationDecision.OpenExternally)
        {
            Observe(OpenExternallyAsync(e.Uri), "open a page in the system browser");
        }
        else
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Blocked a navigation to {Url}", e.Uri);
            }
        }
    }

    // New windows load in the same view (spec), after the same restriction.
    private void OnNewWindowRequested(object? sender, WorkshopNavigationRequestEventArgs e)
    {
        e.Cancel = true;
        Navigate(e.Uri);
    }

    private void OnNavigationCompleted(object? sender, WorkshopNavigatedEventArgs e)
    {
        if (e.IsSuccess && e.Uri is { } uri && _policy.Decide(uri) == NavigationDecision.Load)
        {
            SetCurrent(uri);
        }
        else
        {
            // Only a navigation QMM allowed that failed: the view may show an error page instead of the item Page
            // describes, and the toolbar's Add must not queue it. A link QMM cancelled (another site, steam:) also
            // completes as failed on some engines (WebView2) while the page stays. The last address stays for the
            // address bar.
            if (!e.IsSuccess && e.Uri is { } failed && _policy.Decide(failed) == NavigationDecision.Load)
            {
                Page = NoPage;
            }

            UpdateHistory();
        }

        if (e.IsSuccess && sender is IWorkshopWebView webView)
        {
            Observe(WatchUrlAsync(webView), "watch the page address");
            Observe(_pageScript.RunAsync(), "run the Workshop page script");
        }
    }

    private void OnMessageReceived(object? sender, WorkshopWebMessageEventArgs e)
    {
        switch (_messages.Parse(e.Body))
        {
            case { Type: WorkshopPageMessage.UrlChangedType, Url: { } url } when _policy.Decide(url) == NavigationDecision.Load:
                SetCurrent(url);
                Observe(_pageScript.RunAsync(), "run the Workshop page script");
                break;
            case { Type: WorkshopPageMessage.AddType, Id: { } id } message:
                Observe(AddItemAsync(id, message.Url is { } page && _policy.Decide(page) == NavigationDecision.Load ? page : null), "add a Workshop item to the queue");
                break;
            case { Type: WorkshopPageMessage.RemoveType, Id: { } id }:
                Observe(RemoveItemAsync(id), "remove a Workshop item from the queue");
                break;
            case { Type: WorkshopPageMessage.RequiredItemsType, Id: { } id, RequiredItems: { } required }:
                _required[id] = required;
                break;
            case { Type: WorkshopPageMessage.NoTilesType } message:
                _logger.LogWarning(
                    "The Workshop page script found no item tiles on {Url}; Steam may have changed its markup",
                    message.Url);
                break;
            default:
                break;
        }
    }
}