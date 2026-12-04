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

    // React's minified hydration errors (#418 "server HTML didn't match", #423 "recovered by rendering on the client",
    // and their siblings): a node the script added before React hydrated. React then leaves the page's own buttons
    // without click handlers, as with the cookie banner's "Accept all".
    private static readonly string[] HydrationErrorMarks = ["#418", "#419", "#420", "#421", "#422", "#423", "#425", "hydrat"];

    private static readonly TimeSpan PageTimeout = TimeSpan.FromSeconds(20);

    private static readonly TimeSpan[] RateLimitWaits = [TimeSpan.Zero, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(90)];

    private readonly WorkshopScriptPage _page = new("chromium");

    [Test]
    public async Task TheBrowsePage_GetsOneBadgePerTile_WithoutBreakingReact()
    {
        await _page.LoadAsync(WorkshopBrowserAddresses.BrowseAll.AbsoluteUri, fixture: null);

        await Assertions.Expect(_page.Page.Locator(".qmm-badge").First).ToBeVisibleAsync(new() { Timeout = (float)PageTimeout.TotalMilliseconds });
        await Assert.That(await _page.Page.EvaluateAsync<int>(NestedTilesScript)).IsEqualTo(0);
        await Assert.That(_page.PageErrors.Where(error => HydrationErrorMarks.Any(mark => error.Contains(mark, StringComparison.OrdinalIgnoreCase)))).IsEmpty();
    }

    [Test]
    public async Task TheHub_GetsOneBadgePerTile_WithoutBreakingReact()
    {
        await _page.LoadAsync(WorkshopBrowserAddresses.Hub.AbsoluteUri, fixture: null);

        await Assertions.Expect(_page.Page.Locator(".qmm-badge").First).ToBeVisibleAsync(new() { Timeout = (float)PageTimeout.TotalMilliseconds });
        await Assert.That(await _page.Page.EvaluateAsync<int>(NestedTilesScript)).IsEqualTo(0);
        await Assert.That(_page.PageErrors.Where(error => HydrationErrorMarks.Any(mark => error.Contains(mark, StringComparison.OrdinalIgnoreCase)))).IsEmpty();
    }

    // Steam answers too many requests in a row with an error page ("You've made too many requests recently") in its
    // new page frame, which has none of the detail page's markup. That says nothing about the markup, so the check
    // waits and retries, and skips rather than fails (which would open an issue) when Steam still refuses.
    [Test]
    public async Task ADetailPage_HidesSubscribe_AndReportsItsRequiredItems()
    {
        var rateLimited = true;
        for (var attempt = 0; attempt < RateLimitWaits.Length && rateLimited; attempt++)
        {
            await Task.Delay(RateLimitWaits[attempt]);
            await _page.DisposeAsync();
            await _page.LoadAsync(ItemWithRequiredItems, fixture: null);
            rateLimited = await _page.Page.GetByText("too many requests", new() { Exact = false }).CountAsync() > 0;
        }

        Skip.When(rateLimited, "Steam answered with its \"too many requests\" page every time.");
        var message = await _page.WaitForMessageAsync(WorkshopPageMessage.RequiredItemsType, PageTimeout);
        await Assertions.Expect(_page.Page.Locator("#qmm-banner")).ToBeVisibleAsync();
        await Assertions.Expect(_page.Page.Locator(".game_area_purchase_game, #SubscribeItemBtn").First).ToBeHiddenAsync();
        await Assert.That(message!.RequiredItems!.Select(item => item.Id))
            .IsEquivalentTo([3732022272UL, 3776322157UL, 3782563603UL]);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return _page.DisposeAsync();
    }
}