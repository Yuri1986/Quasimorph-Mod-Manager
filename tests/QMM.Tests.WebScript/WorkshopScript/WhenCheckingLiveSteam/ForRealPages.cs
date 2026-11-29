using Microsoft.Playwright;

using QMM.Core.WorkshopBrowser.Models;
using QMM.Tests.WebScript.Support.Services;

namespace QMM.Tests.WebScript.WorkshopScript.WhenCheckingLiveSteam;

/// <summary>
/// CLAUDE.md "UI testing" layer 3, weekly: the fixture assertions against the real Steam pages, so a markup change
/// shows up as a failed run (which opens an issue) instead of as missing badges. Needs the network; excluded by
/// default and from the nightly Live job.
/// </summary>
[Category("Live")]
[Category("SteamMarkup")]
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

    private readonly WorkshopScriptPage _page = new("chromium");

    [Test]
    public async Task TheBrowsePage_GetsOneBadgePerTile()
    {
        await _page.LoadAsync(WorkshopBrowserAddresses.BrowseAll.AbsoluteUri, fixture: null);

        await Assertions.Expect(_page.Page.Locator(".qmm-badge").First).ToBeVisibleAsync(new() { Timeout = (float)PageTimeout.TotalMilliseconds });
        await Assert.That(await _page.Page.EvaluateAsync<int>(NestedTilesScript)).IsEqualTo(0);
    }

    [Test]
    public async Task TheHub_GetsOneBadgePerTile()
    {
        await _page.LoadAsync(WorkshopBrowserAddresses.Hub.AbsoluteUri, fixture: null);

        await Assertions.Expect(_page.Page.Locator(".qmm-badge").First).ToBeVisibleAsync(new() { Timeout = (float)PageTimeout.TotalMilliseconds });
        await Assert.That(await _page.Page.EvaluateAsync<int>(NestedTilesScript)).IsEqualTo(0);
    }

    [Test]
    public async Task ADetailPage_HidesSubscribe_AndReportsItsRequiredItems()
    {
        await _page.LoadAsync(ItemWithRequiredItems, fixture: null);

        var message = await _page.WaitForMessageAsync(WorkshopPageMessage.RequiredItemsType, PageTimeout);

        await Assertions.Expect(_page.Page.Locator("#qmm-banner")).ToBeVisibleAsync();
        await Assert.That(await _page.Page.Locator(".game_area_purchase_game, #SubscribeItemBtn").CountAsync()).IsGreaterThan(0);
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