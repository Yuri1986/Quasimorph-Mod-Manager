using Microsoft.Playwright;

using QMM.Core.WorkshopBrowser.Models;
using QMM.Tests.WebScript.Support.Models;
using QMM.Tests.WebScript.Support.Services;

namespace QMM.Tests.WebScript.WorkshopScript.WhenCheckingLiveSteam;

/// <summary>
/// CLAUDE.md "UI testing" layer 3, weekly: the fixture assertions against the real Steam pages, so a markup change
/// shows up as a failed run (which opens an issue) instead of as missing badges. Needs the network; excluded by
/// default and from the nightly Live job.
/// </summary>
[Category("Live")]
[Category("SteamMarkup")]
[NotInParallel(SteamRequests.Key)]
public class ForRealPages : IAsyncDisposable
{
    // "Visibly Flensed Augments", a Quasimorph item that lists three required items (seen 2026-11-29).
    private const string ItemWithRequiredItems = "https://steamcommunity.com/sharedfiles/filedetails/?id=3842888790";

    // Tiles nested in another tile of the same item: an item's image and title links got separate badges.
    private const string NestedTilesScript = """
        () => [...document.querySelectorAll('[data-qmm-tile]')]
          .filter(tile => tile.querySelector('[data-qmm-tile="' + tile.getAttribute('data-qmm-tile') + '"]')).length
        """;

    private static readonly TimeSpan PageTimeout = TimeSpan.FromSeconds(20);

    private static readonly TimeSpan ErrorPageWait = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan[] RefusalWaits = [TimeSpan.Zero, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(90)];

    // The texts of Steam's error pages, in its new page frame, which has none of the pages' markup: a burst of requests
    // gets "You've made too many requests recently", a passing fault "Sorry! An error was encountered while processing
    // your request." (issue 222, on the hub).
    private static readonly string[] RefusalTexts = ["too many requests", "error was encountered while processing your request"];

    private readonly WorkshopScriptPage _page = new("chromium");

    [Test]
    public async Task TheBrowsePage_GetsOneBadgePerTile()
    {
        await LoadLiveAsync(WorkshopBrowserAddresses.BrowseAll.AbsoluteUri);

        await Assertions.Expect(_page.Page.Locator(".qmm-badge").First).ToBeVisibleAsync(new() { Timeout = (float)PageTimeout.TotalMilliseconds });
        await Assert.That(await _page.Page.EvaluateAsync<int>(NestedTilesScript)).IsEqualTo(0);
    }

    [Test]
    public async Task TheHub_GetsOneBadgePerTile()
    {
        await LoadLiveAsync(SteamPages.Hub.AbsoluteUri);

        await Assertions.Expect(_page.Page.Locator(".qmm-badge").First).ToBeVisibleAsync(new() { Timeout = (float)PageTimeout.TotalMilliseconds });
        await Assert.That(await _page.Page.EvaluateAsync<int>(NestedTilesScript)).IsEqualTo(0);
    }

    [Test]
    public async Task ADetailPage_HidesSubscribe_AndReportsItsRequiredItems()
    {
        await LoadLiveAsync(ItemWithRequiredItems);

        var message = await _page.WaitForMessageAsync(WorkshopPageMessageType.RequiredItems, PageTimeout);
        await Assertions.Expect(_page.Page.Locator("#qmm-banner")).ToBeVisibleAsync();
        await Assertions.Expect(_page.Page.Locator(".game_area_purchase_game, #SubscribeItemBtn").First).ToBeHiddenAsync();
        await Assert.That(message!.RequiredItems!.Select(item => item.Id))
            .IsEquivalentTo([3732022272UL, 3776322157UL, 3782563603UL]);
    }

    // An error page says nothing about the markup, so every check waits and retries, and skips rather than fails
    // (which would open an issue) when Steam still answers with one.
    private async Task LoadLiveAsync(string url)
    {
        var refused = true;
        for (var attempt = 0; attempt < RefusalWaits.Length && refused; attempt++)
        {
            await Task.Delay(RefusalWaits[attempt]);
            await _page.DisposeAsync();
            await _page.LoadAsync(url, fixture: null);
            refused = await ShowsSteamErrorPageAsync();
        }

        Skip.When(refused, $"Steam answered {url} with an error page every time.");
    }

    // The hub draws its content after the page has loaded, so an error page there can show up late: give it a moment.
    private async Task<bool> ShowsSteamErrorPageAsync()
    {
        var errorPage = RefusalTexts
            .Select(text => _page.Page.GetByText(text, new() { Exact = false }))
            .Aggregate((either, other) => either.Or(other));
        try
        {
            await errorPage.First.WaitForAsync(new() { Timeout = (float)ErrorPageWait.TotalMilliseconds });
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return _page.DisposeAsync();
    }
}