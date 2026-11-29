using QMM.App.WorkshopBrowser.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenOpeningBrowser;

/// <summary>
/// Mods → Open Workshop browser and the queue's double-click show the one browser window.
/// </summary>
public class ForOpener
{
    private readonly WorkshopBrowserViewModelBuilder _builder = new();
    private readonly RecordingWindowService _windows = new();

    [Test]
    public async Task Show_ShowsTheSharedBrowser()
    {
        var browser = _builder.Build();

        new WorkshopBrowserOpener(_windows, browser).Show();

        await Assert.That(_windows.Shown.Single()).IsSameReferenceAs(browser);
    }

    [Test]
    public async Task ShowItem_PointsTheBrowserAtTheItem_ThenShowsIt()
    {
        var browser = _builder.Build();

        new WorkshopBrowserOpener(_windows, browser).ShowItem(3348894966);
        browser.Open();

        await Assert.That(_windows.Shown.Single()).IsSameReferenceAs(browser);
        await Assert.That(browser.Page.ItemId).IsEqualTo(3348894966UL);
    }
}