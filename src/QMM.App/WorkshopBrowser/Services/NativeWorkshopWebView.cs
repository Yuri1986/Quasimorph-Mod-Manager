using Avalonia.Controls;
using Avalonia.Platform;

using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopWebView" /> over Avalonia's <see cref="NativeWebView" /> (WebView2 on Windows, WPE WebKit or
/// WebKitGTK on Linux; ADR 0002). Every engine keeps its cookies and cache in the profile folder, so Steam's age gates
/// and language choice persist.
/// </summary>
public sealed class NativeWorkshopWebView : IWorkshopWebView
{
    private readonly NativeWebView _view;
    private readonly string _profileFolder;
    private readonly string? _webView2Arguments;

    /// <summary>
    /// Creates the control; the engine starts when it is shown.
    /// </summary>
    /// <param name="profileFolder">The persistent profile folder (<c>&lt;AppData&gt;/webview</c>), which must exist.</param>
    /// <param name="webView2Arguments">Extra browser arguments for WebView2 (the test-only DevTools port), or
    /// <see langword="null" />. Passed here because neither WebView2's <c>WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS</c>
    /// variable nor its per-app policy reached QMM's WebView2 when Appium started QMM on the CI runner.</param>
    public NativeWorkshopWebView(string profileFolder, string? webView2Arguments = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(profileFolder);
        _profileFolder = profileFolder;
        _webView2Arguments = webView2Arguments;
        _view = new NativeWebView();
        _view.EnvironmentRequested += OnEnvironmentRequested;
        _view.NavigationStarted += OnNavigationStarted;
        _view.NavigationCompleted += OnNavigationCompleted;
        _view.NewWindowRequested += OnNewWindowRequested;
        _view.WebMessageReceived += OnWebMessageReceived;
    }

    /// <inheritdoc />
    public event EventHandler<WorkshopNavigationRequestEventArgs>? NavigationStarting;

    /// <inheritdoc />
    public event EventHandler<WorkshopNavigationRequestEventArgs>? NewWindowRequested;

    /// <inheritdoc />
    public event EventHandler<WorkshopNavigatedEventArgs>? NavigationCompleted;

    /// <inheritdoc />
    public event EventHandler<WorkshopWebMessageEventArgs>? MessageReceived;

    /// <inheritdoc />
    public Control View => _view;

    /// <inheritdoc />
    public bool CanGoBack => _view.CanGoBack;

    /// <inheritdoc />
    public bool CanGoForward => _view.CanGoForward;

    /// <inheritdoc />
    public void Navigate(Uri uri) => _view.Navigate(uri);

    /// <inheritdoc />
    public void GoBack() => _view.GoBack();

    /// <inheritdoc />
    public void GoForward() => _view.GoForward();

    /// <inheritdoc />
    public void Reload() => _view.Refresh();

    /// <inheritdoc />
    public Task<string?> RunScriptAsync(string script) => _view.InvokeScript(script);

    /// <inheritdoc />
    /// <remarks>
    /// Only removes the handlers. <see cref="NativeWebView" /> (Avalonia.Controls.WebView 12.1.2) is not
    /// <see cref="IDisposable" /> and has no public teardown: its host disposes the native engine adapter when the
    /// control leaves the visual tree, which happens when the browser window closes.
    /// </remarks>
    public void Dispose()
    {
        _view.EnvironmentRequested -= OnEnvironmentRequested;
        _view.NavigationStarted -= OnNavigationStarted;
        _view.NavigationCompleted -= OnNavigationCompleted;
        _view.NewWindowRequested -= OnNewWindowRequested;
        _view.WebMessageReceived -= OnWebMessageReceived;
    }

    // One branch per engine's settings type; the engine itself is chosen by Avalonia for the running OS.
    private void OnEnvironmentRequested(object? sender, WebViewEnvironmentRequestedEventArgs e)
    {
        switch (e)
        {
            case WindowsWebView2EnvironmentRequestedEventArgs webView2:
                webView2.UserDataFolder = _profileFolder;
                if (_webView2Arguments is not null)
                {
                    webView2.AdditionalBrowserArguments = _webView2Arguments;
                }

                break;
            case GtkWebViewEnvironmentRequestedEventArgs gtk:
                gtk.EphemeralDataManager = false;
                gtk.BaseDataDirectory = Path.Combine(_profileFolder, "data");
                gtk.BaseCacheDirectory = Path.Combine(_profileFolder, "cache");
                break;
            case LinuxWpeWebViewEnvironmentRequestedEventArgs wpe:
                wpe.DataDirectory = Path.Combine(_profileFolder, "data");
                wpe.CacheDirectory = Path.Combine(_profileFolder, "cache");
                break;
            default:
                break;
        }
    }

    private void OnNavigationStarted(object? sender, WebViewNavigationStartingEventArgs e)
    {
        if (e.Request is not { } uri)
        {
            return;
        }

        var request = new WorkshopNavigationRequestEventArgs(uri);
        NavigationStarting?.Invoke(this, request);
        e.Cancel = request.Cancel;
    }

    private void OnNewWindowRequested(object? sender, WebViewNewWindowRequestedEventArgs e)
    {
        if (e.Request is not { } uri)
        {
            return;
        }

        var request = new WorkshopNavigationRequestEventArgs(uri);
        NewWindowRequested?.Invoke(this, request);
        e.Handled = request.Cancel;
    }

    private void OnNavigationCompleted(object? sender, WebViewNavigationCompletedEventArgs e) =>
        NavigationCompleted?.Invoke(this, new WorkshopNavigatedEventArgs(e.Request, e.IsSuccess));

    private void OnWebMessageReceived(object? sender, WebMessageReceivedEventArgs e) =>
        MessageReceived?.Invoke(this, new WorkshopWebMessageEventArgs(e.Body));
}