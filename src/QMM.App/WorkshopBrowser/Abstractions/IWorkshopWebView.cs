using Avalonia.Controls;

using QMM.App.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// The Workshop browser's web view (spec "Stack": behind an interface so a Linux problem can be fixed by swapping the
/// implementation). Created by <see cref="IWorkshopWebViewFactory" /> when the browser window opens and disposed when
/// it closes. Its events are raised on the UI thread.
/// </summary>
public interface IWorkshopWebView : IDisposable
{
    /// <summary>
    /// The control that shows the pages.
    /// </summary>
    Control View { get; }

    /// <summary>
    /// Whether there is a page to go back to.
    /// </summary>
    bool CanGoBack { get; }

    /// <summary>
    /// Whether there is a page to go forward to.
    /// </summary>
    bool CanGoForward { get; }

    /// <summary>
    /// Raised before every top-level navigation, including links and redirects; cancellable.
    /// </summary>
    event EventHandler<WorkshopNavigationRequestEventArgs>? NavigationStarting;

    /// <summary>
    /// Raised when a page asks to open a new window. Cancelling it stops the new window.
    /// </summary>
    event EventHandler<WorkshopNavigationRequestEventArgs>? NewWindowRequested;

    /// <summary>
    /// Raised when a navigation finished, successfully or not.
    /// </summary>
    event EventHandler<WorkshopNavigatedEventArgs>? NavigationCompleted;

    /// <summary>
    /// Raised when a page posts a message through <c>invokeCSharpAction</c>.
    /// </summary>
    event EventHandler<WorkshopWebMessageEventArgs>? MessageReceived;

    /// <summary>
    /// Loads <paramref name="uri" />. Before the engine is ready, the address is loaded once it is.
    /// </summary>
    void Navigate(Uri uri);

    /// <summary>
    /// Goes back one page, if there is one.
    /// </summary>
    void GoBack();

    /// <summary>
    /// Goes forward one page, if there is one.
    /// </summary>
    void GoForward();

    /// <summary>
    /// Reloads the page.
    /// </summary>
    void Reload();

    /// <summary>
    /// Runs <paramref name="script" /> in the current page.
    /// </summary>
    /// <exception cref="InvalidOperationException">No page is loaded yet.</exception>
    Task<string?> RunScriptAsync(string script);
}