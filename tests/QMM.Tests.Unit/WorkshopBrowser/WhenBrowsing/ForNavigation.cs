using QMM.Core.Shell.Exceptions;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenBrowsing;

/// <summary>
/// Spec "Workshop browser", window and navigation: the toolbar, the restriction to <c>steamcommunity.com</c>, new
/// windows in the same view, and page changes through the History API.
/// </summary>
public class ForNavigation
{
    private const string Item = "https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966";

    private readonly WorkshopBrowserViewModelBuilder _builder = new();

    private FakeWorkshopWebView WebView => _builder.WebViews.Last;

    [Test]
    public async Task ALinkToAnotherSite_OpensInTheSystemBrowser_AndTheRestrictionHolds()
    {
        var browser = _builder.Build();
        browser.Open();

        var loaded = WebView.Follow(new Uri("https://store.steampowered.com/app/2059170/"));

        await Assert.That(loaded).IsFalse();
        await Assert.That(_builder.Shell.Opened).IsEquivalentTo(["https://store.steampowered.com/app/2059170/"]);
        await Assert.That(WebView.Current).IsEqualTo(WorkshopBrowserAddresses.BrowseAll);
        await Assert.That(browser.Notice).Contains("store.steampowered.com");
    }

    [Test]
    public async Task ASteamLink_IsBlocked_AndNothingOpens()
    {
        var browser = _builder.Build();
        browser.Open();

        var loaded = WebView.Follow(new Uri("steam://url/CommunityFilePage/3348894966"));

        await Assert.That(loaded).IsFalse();
        await Assert.That(_builder.Shell.Opened).IsEmpty();
    }

    [Test]
    public async Task AnExternalLinkThatCantOpen_SaysSo()
    {
        _builder.Shell.Failure = new ShellLaunchException("No browser.");
        var browser = _builder.Build();
        browser.Open();

        WebView.Follow(new Uri("https://github.com/owner/repo"));

        await Assert.That(browser.Notice).Contains("No browser.");
    }

    [Test]
    public async Task ANewWindow_LoadsInTheSameView()
    {
        var browser = _builder.Build();
        browser.Open();

        var handled = WebView.RequestNewWindow(new Uri(Item));

        await Assert.That(handled).IsTrue();
        await Assert.That(_builder.WebViews.Created).Count().IsEqualTo(1);
        await Assert.That(WebView.Current).IsEqualTo(new Uri(Item));
        await Assert.That(browser.Page.ItemId).IsEqualTo(3348894966UL);
    }

    [Test]
    public async Task ANewWindowForAnotherSite_OpensInTheSystemBrowser()
    {
        var browser = _builder.Build();
        browser.Open();

        var handled = WebView.RequestNewWindow(new Uri("https://example.com/"));

        await Assert.That(handled).IsTrue();
        await Assert.That(_builder.Shell.Opened).IsEquivalentTo(["https://example.com/"]);
        await Assert.That(WebView.Current).IsEqualTo(WorkshopBrowserAddresses.BrowseAll);
    }

    [Test]
    public async Task ACompletedNavigation_UpdatesTheAddressPageAndHistory_AndRunsTheUrlWatcher()
    {
        var browser = _builder.Build();
        browser.Open();

        WebView.Follow(new Uri(Item));

        await Assert.That(browser.Address).IsEqualTo(Item);
        await Assert.That(browser.CurrentUrl).IsEqualTo(new Uri(Item));
        await Assert.That(browser.Page).IsEqualTo(new WorkshopPage(WorkshopPageMode.Detail, 3348894966));
        await Assert.That(browser.CanGoBack).IsTrue();
        await Assert.That(browser.BackCommand.CanExecute(null)).IsTrue();
        await Assert.That(browser.CanGoForward).IsFalse();
        await Assert.That(WebView.Scripts).Count().IsEqualTo(2);
        await Assert.That(WebView.Scripts.Distinct().Single()).IsEqualTo(WorkshopBrowserScripts.UrlWatcher);
    }

    [Test]
    public async Task AHistoryApiChange_ReportedByThePage_UpdatesTheCurrentItem()
    {
        var browser = _builder.Build();
        browser.Open();

        WebView.Post($$"""{"type":"url","url":"{{Item}}"}""");

        await Assert.That(browser.Address).IsEqualTo(Item);
        await Assert.That(browser.Page.ItemId).IsEqualTo(3348894966UL);
        await Assert.That(browser.AddToQueueCommand.CanExecute(null)).IsTrue();
    }

    [Test]
    [Arguments("""{"type":"url","url":"https://example.com/sharedfiles/filedetails/?id=3348894966"}""")]
    [Arguments("""{"type":"url"}""")]
    [Arguments("""{"type":"add","id":"3348894966","url":"https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966"}""")]
    [Arguments("garbage")]
    public async Task OtherMessages_DontChangeThePage(string body)
    {
        var browser = _builder.Build();
        browser.Open();

        WebView.Post(body);

        await Assert.That(browser.CurrentUrl).IsEqualTo(WorkshopBrowserAddresses.BrowseAll);
        await Assert.That(browser.Page.ItemId).IsNull();
    }

    [Test]
    public async Task AFailedNavigation_KeepsTheLastPage()
    {
        var browser = _builder.Build();
        browser.Open();

        WebView.Fail(new Uri(Item));

        await Assert.That(browser.CurrentUrl).IsEqualTo(WorkshopBrowserAddresses.BrowseAll);
        await Assert.That(WebView.Scripts).Count().IsEqualTo(1);
    }

    [Test]
    public async Task AFailedNavigation_ClearsThePagesId()
    {
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Item));

        WebView.Fail(new Uri("https://steamcommunity.com/sharedfiles/filedetails/?id=1"));

        await Assert.That(browser.Page.ItemId).IsNull();
        await Assert.That(browser.AddToQueueCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    [Arguments("https://store.steampowered.com/app/2059170/")]
    [Arguments("steam://url/CommunityFilePage/3348894966")]
    public async Task ACancelledLinkReportedAsFailed_KeepsThePagesId(string link)
    {
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Item));
        WebView.CompletesCancelledAsFailed = true;

        var loaded = WebView.Follow(new Uri(link));

        await Assert.That(loaded).IsFalse();
        await Assert.That(browser.Page.ItemId).IsEqualTo(3348894966UL);
        await Assert.That(browser.AddToQueueCommand.CanExecute(null)).IsTrue();
    }

    [Test]
    public async Task BackForwardReloadAndHome_DriveTheWebView()
    {
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Item));

        browser.BackCommand.Execute(null);
        await Assert.That(browser.CurrentUrl).IsEqualTo(WorkshopBrowserAddresses.BrowseAll);
        await Assert.That(browser.ForwardCommand.CanExecute(null)).IsTrue();

        browser.ForwardCommand.Execute(null);
        await Assert.That(browser.CurrentUrl).IsEqualTo(new Uri(Item));

        browser.ReloadCommand.Execute(null);
        await Assert.That(WebView.Reloads).IsEqualTo(1);

        browser.HomeCommand.Execute(null);
        await Assert.That(browser.CurrentUrl).IsEqualTo(new Uri("https://steamcommunity.com/workshop/browse/?appid=2059170"));
        await Assert.That(browser.Page.Mode).IsEqualTo(WorkshopPageMode.Browse);
    }

    [Test]
    [Arguments("steamcommunity.com/sharedfiles/filedetails/?id=3348894966", Item, null)]
    [Arguments("  https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966 ", Item, null)]
    [Arguments("https://github.com/owner/repo", null, "https://github.com/owner/repo")]
    public async Task TheAddressBar_LoadsSteamCommunity_AndSendsOtherSitesOut(string typed, string? loaded, string? external)
    {
        var browser = _builder.Build();
        browser.Open();

        browser.Address = typed;
        browser.GoCommand.Execute(null);

        await Assert.That(browser.CurrentUrl).IsEqualTo(new Uri(loaded ?? WorkshopBrowserAddresses.BrowseAll.AbsoluteUri));
        string[] expected = external is null ? [] : [external];
        await Assert.That(_builder.Shell.Opened).IsEquivalentTo(expected);
    }

    [Test]
    public async Task AnAddressBarTextThatIsntAnAddress_SaysSo()
    {
        var browser = _builder.Build();
        browser.Open();

        browser.Address = "not an address";
        browser.GoCommand.Execute(null);

        await Assert.That(browser.Notice).IsEqualTo("not an address isn't a web address.");
        await Assert.That(browser.CurrentUrl).IsEqualTo(WorkshopBrowserAddresses.BrowseAll);
    }
}