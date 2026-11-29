namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// Runs <c>Assets/workshop.js</c> in the Workshop browser's pages and keeps its badges current (spec "In-page
/// badges"): the installed and queued IDs after each run and after each change to the queue or the library. A missing
/// or broken script never stops the browser.
/// </summary>
public interface IWorkshopPageScriptHost
{
    /// <summary>
    /// Starts serving <paramref name="webView" /> (when the browser window opens).
    /// </summary>
    void Attach(IWorkshopWebView webView);

    /// <summary>
    /// Stops serving the web view (when the window closes).
    /// </summary>
    void Detach();

    /// <summary>
    /// Runs the page script in the current page, then hands it the installed and queued IDs. Call it after each
    /// completed navigation and each History API address change; the script sets itself up once per document.
    /// </summary>
    Task RunAsync();
}