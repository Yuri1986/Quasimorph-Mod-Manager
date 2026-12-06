using QMM.App.Dialogs.Abstractions;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.ViewModels;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopBrowserOpener" /> that points the shared <see cref="WorkshopBrowserViewModel" /> at the page and
/// shows its window through <see cref="IWindowService" /> (which brings an open window to the front).
/// </summary>
public sealed class WorkshopBrowserOpener : IWorkshopBrowserOpener
{
    private readonly IWindowService _windows;
    private readonly WorkshopBrowserViewModel _browser;

    public WorkshopBrowserOpener(IWindowService windows, WorkshopBrowserViewModel browser)
    {
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(browser);
        _windows = windows;
        _browser = browser;
    }

    /// <inheritdoc />
    public void Show() => _windows.Show(_browser);

    /// <inheritdoc />
    public void ShowItem(ulong id)
    {
        _browser.ShowItem(id);
        _windows.Show(_browser);
    }
}