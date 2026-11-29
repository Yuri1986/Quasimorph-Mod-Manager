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

    /// <summary>
    /// Creates the control; the engine starts when it is shown.
    /// </summary>
    /// <param name="profileFolder">The persistent profile folder (<c>&lt;AppData&gt;/webview</c>), which must exist.</param>
    public NativeWorkshopWebView(string profileFolder)
    {
        ArgumentException.ThrowIfNullOrEmpty(profileFolder);
        _profileFolder = profileFolder;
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