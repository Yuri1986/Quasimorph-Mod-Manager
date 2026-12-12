namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// The Workshop browser window's page, as <see cref="IWorkshopPageActions" /> tells it what its actions did. Called on
/// the UI thread.
/// </summary>
public interface IWorkshopBrowserPage
{
    /// <summary>
    /// The page moved to <paramref name="url" /> through the History API, an address the browser loads: the window
    /// shows it and runs the page script again.
    /// </summary>
    /// <param name="url">The page's new address.</param>
    void ShowPage(Uri url);

    /// <summary>
    /// Shows a short notice under the toolbar, or none.
    /// </summary>
    /// <param name="notice">The notice, or <see langword="null" />.</param>
    void ShowNotice(string? notice);
}