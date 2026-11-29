using QMM.App.Dialogs.Abstractions;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.ViewModels;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopBrowserOpener" /> that points the shared <see cref="WorkshopBrowserViewModel" /> at the page and
/// shows its window through <see cref="IWindowService" /> (which brings an open window to the front).
/// </summary>
public sealed class WorkshopBrowserOpener(IWindowService windows, WorkshopBrowserViewModel browser) : IWorkshopBrowserOpener
{
    /// <inheritdoc />
    public void Show() => windows.Show(browser);

    /// <inheritdoc />
    public void ShowItem(ulong id)
    {
        browser.ShowItem(id);
        windows.Show(browser);
    }
}