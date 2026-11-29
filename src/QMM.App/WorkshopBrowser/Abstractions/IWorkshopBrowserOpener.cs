namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// Opens the Workshop browser window, or brings it to the front (Mods → Open Workshop browser, and double-click on a
/// queue entry).
/// </summary>
public interface IWorkshopBrowserOpener
{
    /// <summary>
    /// Shows the browser on its current page, or on the start page when it opens.
    /// </summary>
    void Show();

    /// <summary>
    /// Shows the browser on the page of Workshop item <paramref name="id" />.
    /// </summary>
    void ShowItem(ulong id);
}