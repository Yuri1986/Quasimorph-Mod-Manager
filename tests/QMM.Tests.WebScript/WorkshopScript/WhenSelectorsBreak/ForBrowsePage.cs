using Microsoft.Playwright;

using QMM.Core.WorkshopBrowser.Models;
using QMM.Tests.WebScript.Support.Services;

namespace QMM.Tests.WebScript.WorkshopScript.WhenSelectorsBreak;

/// <summary>
/// Spec "In-page badges": a browse page where no tile is found posts one <c>notiles</c> message (QMM logs one warning),
/// and the page keeps working.
/// </summary>
[Arguments("chromium")]
[Arguments("webkit")]
public class ForBrowsePage : IAsyncDisposable
{
    private const string Url = "https://steamcommunity.com/workshop/browse/?appid=2059170";

    private readonly WorkshopScriptPage _page;

    public ForBrowsePage(string browserName)
    {
        _page = new(browserName);
    }

    [Test]
    public async Task OneNoTilesMessage_IsPosted()
    {
        // A paused clock, as below: the check is due 5 s after the load, and nothing more may follow it.
        await _page.LoadAsync(Url, "browse-broken.html", pausedClock: true);
        await _page.Page.Clock.RunForAsync(5500);
        var message = (await _page.MessagesAsync()).FirstOrDefault(item => item.Type == WorkshopPageMessageType.NoTiles);
        await _page.Page.Clock.RunForAsync(10000);

        await Assert.That(message!.Url).IsEqualTo(new Uri(Url));
        await Assert.That((await _page.MessagesAsync()).Count(item => item.Type == WorkshopPageMessageType.NoTiles)).IsEqualTo(1);
        await Assertions.Expect(_page.Page.Locator(".qmm-badge")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task AnotherPageReachedThroughTheHistoryApi_IsReportedAgain()
    {
        // A paused clock, as below: each address's check is due 5 s after the script ran for it.
        await _page.LoadAsync(Url, "browse-broken.html", pausedClock: true);
        await _page.Page.Clock.RunForAsync(5500);

        await _page.Page.EvaluateAsync("() => history.pushState({}, '', '/workshop/browse/?appid=2059170&p=2')");
        await _page.RunScriptAsync();
        await _page.Page.Clock.RunForAsync(5500);

        var urls = (await _page.MessagesAsync())
            .Where(item => item.Type == WorkshopPageMessageType.NoTiles)
            .Select(item => item.Url!.AbsoluteUri)
            .ToList();
        await Assert.That(urls).IsEquivalentTo(
            [Url, "https://steamcommunity.com/workshop/browse/?appid=2059170&p=2"],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ThePreviousAddressesCheck_DoesntReportThePageReachedMeanwhile()
    {
        // A paused clock, so the check's timing doesn't depend on how fast the machine is: on a busy runner a wall-clock
        // read meant for 5.8 s came late enough to see the new address's own (correct) report.
        await _page.LoadAsync(Url, "browse-broken.html", pausedClock: true);
        await _page.Page.Clock.RunForAsync(2000);

        await _page.Page.EvaluateAsync("() => history.pushState({}, '', '/workshop/browse/?appid=2059170&p=2')");
        await _page.RunScriptAsync();
        // The first address's check was due 5 s after the load; the new address's comes 5 s after its refresh (7 s).
        await _page.Page.Clock.RunForAsync(3800);
        var early = (await _page.MessagesAsync()).Count(item => item.Type == WorkshopPageMessageType.NoTiles);
        await _page.Page.Clock.RunForAsync(1500);
        var message = (await _page.MessagesAsync()).FirstOrDefault(item => item.Type == WorkshopPageMessageType.NoTiles);

        await Assert.That(early).IsEqualTo(0);
        await Assert.That(message!.Url).IsEqualTo(new Uri("https://steamcommunity.com/workshop/browse/?appid=2059170&p=2"));
    }

    [Test]
    public async Task APageReachedThroughTheHistoryApi_WhoseTilesArentFound_IsReported_DespiteThePreviousPagesTiles()
    {
        // A paused clock, as above. The first page's tiles are found, and still are by the draw right after the History
        // API change (the page hasn't re-rendered yet). Then the page swaps every item link for one the selectors don't
        // find, keeping the tile elements and the marks the script left on them.
        await _page.LoadAsync(Url, "browse.html", pausedClock: true);
        await _page.Page.Clock.RunForAsync(5500);

        await _page.Page.EvaluateAsync("() => history.pushState({}, '', '/workshop/browse/?appid=2059170&p=2')");
        await _page.RunScriptAsync();
        await _page.Page.EvaluateAsync("""
            () => {
              for (const link of document.querySelectorAll('#root a[href*="filedetails"]')) {
                const replacement = document.createElement('a');
                replacement.href = 'https://steamcommunity.com/sharedfiles/details/' + link.textContent;
                replacement.textContent = link.textContent;
                link.replaceWith(replacement);
              }
            }
            """);
        await _page.Page.Clock.RunForAsync(5500);

        var urls = (await _page.MessagesAsync())
            .Where(item => item.Type == WorkshopPageMessageType.NoTiles)
            .Select(item => item.Url!.AbsoluteUri)
            .ToList();
        await Assert.That(urls).IsEquivalentTo(["https://steamcommunity.com/workshop/browse/?appid=2059170&p=2"]);
    }

    [Test]
    public async Task TilesThePageAddsJustBeforeTheCheck_AreCounted()
    {
        // A paused clock, as above. The page shows its tiles 4.8 s after the load, so the draw they schedule would come
        // only after the check (due at 5 s).
        await _page.LoadAsync(Url, "browse-broken.html", pausedClock: true);
        await _page.Page.Clock.RunForAsync(4800);

        await _page.Page.EvaluateAsync("""
            () => {
              const tile = document.createElement('div');
              tile.innerHTML = '<a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3900000001">Fixture Mod Four</a>';
              document.body.appendChild(tile);
            }
            """);
        await _page.Page.Clock.RunForAsync(5000);

        await Assert.That((await _page.MessagesAsync()).Count(item => item.Type == WorkshopPageMessageType.NoTiles)).IsEqualTo(0);
        await Assertions.Expect(_page.Page.Locator(".qmm-badge")).ToHaveCountAsync(1);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return _page.DisposeAsync();
    }
}