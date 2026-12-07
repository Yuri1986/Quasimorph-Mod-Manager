using Avalonia.Controls;

using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Models;

namespace QMM.Tests.Common.WorkshopBrowser.Services;

/// <summary>
/// An <see cref="IWorkshopWebView" /> without an engine: it records what it was asked to do, and tests raise its events
/// as a page would. Navigating raises <see cref="NavigationStarting" /> and, unless cancelled, completes at once with a
/// history like a browser's.
/// </summary>
public sealed class FakeWorkshopWebView : IWorkshopWebView
{
    private readonly List<Uri> _history = [];
    private readonly List<string> _scripts = [];
    private int _position = -1;

    /// <inheritdoc />
    public event EventHandler<WorkshopNavigationRequestEventArgs>? NavigationStarting;

    /// <inheritdoc />
    public event EventHandler<WorkshopNavigationRequestEventArgs>? NewWindowRequested;

    /// <inheritdoc />
    public event EventHandler<WorkshopNavigatedEventArgs>? NavigationCompleted;

    /// <inheritdoc />
    public event EventHandler<WorkshopWebMessageEventArgs>? MessageReceived;

    /// <inheritdoc />
    /// <remarks>A text block named <c>FakeWebView</c>, created on first use (so tests without a UI thread work).</remarks>
    public Control View => field ??= new TextBlock { Name = "FakeWebView", Text = "Fake web view" };

    /// <inheritdoc />
    public bool CanGoBack => _position > 0;

    /// <inheritdoc />
    public bool CanGoForward => _position < _history.Count - 1;

    /// <summary>
    /// The page shown.
    /// </summary>
    public Uri? Current => _position >= 0 ? _history[_position] : null;

    /// <summary>
    /// The scripts run in the pages, in order.
    /// </summary>
    public IReadOnlyList<string> Scripts => _scripts;

    /// <summary>
    /// How many times the page was reloaded.
    /// </summary>
    public int Reloads { get; private set; }

    /// <summary>
    /// Whether the web view was disposed.
    /// </summary>
    public bool IsDisposed { get; private set; }

    /// <summary>
    /// Whether a cancelled navigation completes as a failure, as WebView2 reports it; by default it doesn't complete.
    /// </summary>
    public bool CompletesCancelledAsFailed { get; set; }

    /// <inheritdoc />
    public void Navigate(Uri uri) => Follow(uri);

    /// <summary>
    /// Follows a link in the page: raises <see cref="NavigationStarting" /> and loads the page unless it was cancelled.
    /// </summary>
    /// <returns>Whether the page loaded.</returns>
    public bool Follow(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        var request = new WorkshopNavigationRequestEventArgs(uri);
        NavigationStarting?.Invoke(this, request);
        if (request.Cancel)
        {
            if (CompletesCancelledAsFailed)
            {
                NavigationCompleted?.Invoke(this, new WorkshopNavigatedEventArgs(uri, false));
            }

            return false;
        }

        _history.RemoveRange(_position + 1, _history.Count - _position - 1);
        _history.Add(uri);
        _position = _history.Count - 1;
        NavigationCompleted?.Invoke(this, new WorkshopNavigatedEventArgs(uri, true));
        return true;
    }

    /// <summary>
    /// A page asks for a new window.
    /// </summary>
    /// <returns>Whether the request was handled (no new window opens).</returns>
    public bool RequestNewWindow(Uri uri)
    {
        var request = new WorkshopNavigationRequestEventArgs(uri);
        NewWindowRequested?.Invoke(this, request);
        return request.Cancel;
    }

    /// <summary>
    /// A page posts <paramref name="body" /> through <c>invokeCSharpAction</c>.
    /// </summary>
    public void Post(string body) => MessageReceived?.Invoke(this, new WorkshopWebMessageEventArgs(body));

    /// <summary>
    /// A navigation fails.
    /// </summary>
    public void Fail(Uri uri) => NavigationCompleted?.Invoke(this, new WorkshopNavigatedEventArgs(uri, false));

    /// <inheritdoc />
    public void GoBack()
    {
        if (CanGoBack)
        {
            _position--;
            NavigationCompleted?.Invoke(this, new WorkshopNavigatedEventArgs(Current, true));
        }
    }

    /// <inheritdoc />
    public void GoForward()
    {
        if (CanGoForward)
        {
            _position++;
            NavigationCompleted?.Invoke(this, new WorkshopNavigatedEventArgs(Current, true));
        }
    }

    /// <inheritdoc />
    public void Reload() => Reloads++;

    /// <inheritdoc />
    public Task<string?> RunScriptAsync(string script)
    {
        _scripts.Add(script);
        return Task.FromResult<string?>(null);
    }

    /// <inheritdoc />
    public void Dispose() => IsDisposed = true;
}