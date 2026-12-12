using QMM.App.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenOpeningBrowser;

/// <summary>
/// Spec "Workshop browser": the start page from the settings, the queue's double-click opening an item here, the web
/// view living only while the window is open, and the Linux missing-engine explanation.
/// </summary>
public class ForWindowLifetime
{
    private readonly WorkshopBrowserViewModelBuilder _builder = new();

    [Test]
    public async Task Opening_LoadsTheStartPageFromTheSettings()
    {
        // Not the browse list, which is also the fallback, so a start page that is ignored fails here.
        _builder.Settings.CurrentValue.WorkshopStartPage = "https://steamcommunity.com/app/2059170/workshop/";
        var browser = _builder.Build();

        browser.Open();

        await Assert.That(browser.IsOpen).IsTrue();
        await Assert.That(browser.WebView).IsSameReferenceAs(_builder.WebViews.Last);
        await Assert.That(_builder.WebViews.Last.Current).IsEqualTo(new Uri("https://steamcommunity.com/app/2059170/workshop/"));
        await Assert.That(browser.Page.Mode).IsEqualTo(WorkshopPageMode.Hub);
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("https://example.com/")]
    [Arguments("not a url")]
    public async Task AnUnusableStartPage_FallsBackToTheBrowseList(string? startPage)
    {
        _builder.Settings.CurrentValue.WorkshopStartPage = startPage;
        var browser = _builder.Build();

        browser.Open();

        await Assert.That(_builder.WebViews.Last.Current).IsEqualTo(WorkshopBrowserAddresses.BrowseAll);
    }

    [Test]
    public async Task AnItemRequestedBeforeOpening_IsTheFirstPage()
    {
        var browser = _builder.Build();

        browser.ShowItem(3348894966);
        browser.Open();

        await Assert.That(_builder.WebViews.Last.Current)
            .IsEqualTo(new Uri("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966"));
    }

    [Test]
    public async Task AnItemRequestedWhileOpen_LoadsAtOnce()
    {
        var browser = _builder.Build();
        browser.Open();

        browser.ShowItem(3469678797);

        await Assert.That(browser.Page.ItemId).IsEqualTo(3469678797UL);
        await Assert.That(_builder.WebViews.Created).Count().IsEqualTo(1);
    }

    [Test]
    public async Task OpeningTwice_KeepsOneWebView()
    {
        var browser = _builder.Build();

        browser.Open();
        browser.Open();

        await Assert.That(_builder.WebViews.Created).Count().IsEqualTo(1);
    }

    [Test]
    public async Task Closing_DisposesTheWebView_AndReopeningStartsAgain()
    {
        var browser = _builder.Build();
        browser.Open();
        var first = _builder.WebViews.Last;
        first.Follow(new Uri("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966"));

        browser.Close();

        await Assert.That(first.IsDisposed).IsTrue();
        await Assert.That(browser.IsOpen).IsFalse();
        await Assert.That(browser.CanGoBack).IsFalse();
        await Assert.That(browser.HomeCommand.CanExecute(null)).IsFalse();

        // Events of the closed web view no longer reach the browser.
        first.Post("""{"type":"url","url":"https://steamcommunity.com/sharedfiles/filedetails/?id=3469678797"}""");
        await Assert.That(browser.Page.ItemId).IsNull();

        browser.Open();
        await Assert.That(_builder.WebViews.Created).Count().IsEqualTo(2);
        await Assert.That(_builder.WebViews.Last.Current).IsEqualTo(WorkshopBrowserAddresses.BrowseAll);
    }

    [Test]
    public async Task WithoutAnEngine_ItExplainsWhatToInstall_AndCreatesNoWebView()
    {
        _builder.Engine.Status = new WebViewEngineStatus(false, null, "WebKitGtk library is not installed.");
        var browser = _builder.Build();

        browser.Open();

        await Assert.That(browser.IsOpen).IsFalse();
        await Assert.That(browser.IsEngineMissing).IsTrue();
        await Assert.That(browser.EngineMissingMessage).Contains("WebKitGtk library is not installed.");
        await Assert.That(browser.EngineMissingMessage).Contains(WorkshopBrowserViewModelBuilder.EngineHint);
        await Assert.That(browser.EngineMissingMessage).Contains("(Add mod → Workshop or GitHub link or ID...)");
        await Assert.That(_builder.WebViews.Created).IsEmpty();
        await Assert.That(browser.HomeCommand.CanExecute(null)).IsFalse();
        await Assert.That(browser.AddToQueueCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task AnEngineInstalledLater_IsUsedOnTheNextOpen()
    {
        _builder.Engine.Status = new WebViewEngineStatus(false, null, "missing");
        var browser = _builder.Build();
        browser.Open();
        browser.Close();

        _builder.Engine.Status = new WebViewEngineStatus(true, "WebKitGtk 2.44.0", null);
        browser.Open();

        await Assert.That(browser.IsEngineMissing).IsFalse();
        await Assert.That(browser.IsOpen).IsTrue();
    }
}