using Microsoft.Playwright;

using QMM.Core.WorkshopBrowser.Models;
using QMM.Tests.WebScript.Support.Services;

namespace QMM.Tests.WebScript.WorkshopScript.WhenShowingBrowsePage;

/// <summary>
/// Spec "In-page badges", browse pages: a badge per tile, "Add" / "✓ Installed" / "– Queued", JS → C# messages, and
/// the hidden "Install Steam" button.
/// </summary>
[Arguments("chromium")]
[Arguments("webkit")]
public class ForFixturePage : IAsyncDisposable
{
    private const string Url = "https://steamcommunity.com/workshop/browse/?appid=2059170";

    private readonly WorkshopScriptPage _page;

    public ForFixturePage(string browserName)
    {
        _page = new(browserName);
    }

    private ILocator Badges => _page.Page.Locator(".qmm-badge");

    [Test]
    public async Task EveryTile_GetsOneAddBadge()
    {
        await _page.LoadAsync(Url, "browse.html");

        await Assertions.Expect(Badges).ToHaveCountAsync(3);
        await Assertions.Expect(_page.Page.Locator(".JnRpQcV2qgY- > .qmm-badge")).ToHaveCountAsync(3);
        await Assertions.Expect(Badges).ToHaveTextAsync(["Add", "Add", "Add"]);
    }

    [Test]
    public async Task InstalledAndQueuedItems_ShowTheirBadges()
    {
        await _page.LoadAsync(Url, "browse.html");

        await _page.SetStateAsync([3754620214], [3842621945]);

        await Assertions.Expect(Badges).ToHaveTextAsync(["✓ Installed", "– Queued", "Add"]);
    }

    [Test]
    public async Task ClickingAdd_PostsAnAddMessage_AndStaysOnThePage()
    {
        await _page.LoadAsync(Url, "browse.html");

        await Badges.Nth(2).ClickAsync();

        var message = (await _page.MessagesAsync()).Single();
        await Assert.That(message.Type).IsEqualTo(WorkshopPageMessageType.Add);
        await Assert.That(message.Id).IsEqualTo(3847706889UL);
        await Assert.That(message.Url!.AbsoluteUri).Contains("id=3847706889");
        await Assert.That(_page.Page.Url).IsEqualTo(Url);
    }

    [Test]
    public async Task ClickingQueued_PostsARemoveMessage()
    {
        await _page.LoadAsync(Url, "browse.html");
        await _page.SetStateAsync([], [3754620214]);

        await Badges.First.ClickAsync();

        var message = (await _page.MessagesAsync()).Single();
        await Assert.That(message.Type).IsEqualTo(WorkshopPageMessageType.Remove);
        await Assert.That(message.Id).IsEqualTo(3754620214UL);
    }

    [Test]
    public async Task ClickingInstalled_PostsNothing()
    {
        await _page.LoadAsync(Url, "browse.html");
        await _page.SetStateAsync([3754620214], []);

        await Badges.First.ClickAsync();

        await Assert.That(await _page.MessagesAsync()).IsEmpty();
    }

    [Test]
    public async Task TheInstallSteamButton_IsHidden_NotRemoved()
    {
        await _page.LoadAsync(Url, "browse.html");

        await Assertions.Expect(_page.Page.Locator(".header_installsteam_btn")).ToHaveCountAsync(1);
        await Assertions.Expect(_page.Page.Locator(".header_installsteam_btn")).ToBeHiddenAsync();
    }

    [Test]
    public async Task RunningTheScriptAgain_DrawsNoSecondBadge()
    {
        await _page.LoadAsync(Url, "browse.html");

        await _page.RunScriptAsync();
        await _page.RunScriptAsync();

        await Assertions.Expect(Badges).ToHaveCountAsync(3);
        await Assertions.Expect(_page.Page.Locator("#qmm-style")).ToHaveCountAsync(1);
    }

    [Test]
    public async Task ATileSteamAddsDuringADraw_GetsABadgeToo()
    {
        await _page.LoadAsync(Url, "browse.html");

        // Steam adds a tile while the script draws its badges (after it collected the tiles to draw).
        await _page.Page.EvaluateAsync("""
            () => {
              const setAttribute = Element.prototype.setAttribute;
              let added = false;
              Element.prototype.setAttribute = function (name, value) {
                setAttribute.call(this, name, value);
                if (!added && name === 'data-qmm-url') {
                  added = true;
                  const tile = document.createElement('div');
                  tile.className = 'JnRpQcV2qgY- Panel';
                  tile.innerHTML = '<div class="T1tle-"><a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3900000001">Fixture Mod Four</a></div>';
                  document.querySelector('#root > .Panel').appendChild(tile);
                }
              };
            }
            """);
        await _page.SetStateAsync([], []);

        await Assertions.Expect(Badges).ToHaveCountAsync(4);
    }

    [Test]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?l=english&id=3900000003", 4)]
    [Arguments("https://steamcommunity.com/workshop/filedetails?ID=3900000003", 4)]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=12345&id=3900000003", 3)]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/changelog/3900000003", 3)]
    public async Task ATileLinks_ToAnItemAsQmmReadsItemAddresses(string href, int badges)
    {
        // The rule of IWorkshopUrls.TryGetPageItemId on a detail path: the first "id" parameter, in any case and at any
        // place in the query, decides (review AF-C8).
        await _page.LoadAsync(Url, "browse.html");

        await _page.Page.EvaluateAsync(
            """
            href => {
              const tile = document.createElement('div');
              tile.className = 'JnRpQcV2qgY- Panel';
              const link = document.createElement('a');
              link.href = href;
              link.textContent = 'Fixture Mod Four';
              tile.appendChild(link);
              document.querySelector('#root > .Panel').appendChild(tile);
            }
            """,
            href);
        await _page.SetStateAsync([], []);

        await Assertions.Expect(Badges).ToHaveCountAsync(badges);
    }

    [Test]
    public async Task AFailedDraw_IsPostedOnce_ForQmmToLog()
    {
        await _page.LoadAsync(Url, "browse.html");

        await _page.Page.EvaluateAsync("() => { Element.prototype.closest = () => { throw new Error('closest broke'); }; }");
        await _page.SetStateAsync([], []);
        await _page.SetStateAsync([], [3754620214]);

        var errors = (await _page.MessagesAsync()).Where(message => message.Type == WorkshopPageMessageType.ScriptError).ToList();
        await Assert.That(errors).Count().IsEqualTo(1);
        await Assert.That(errors[0].Error).Contains("closest broke");
        await Assert.That(errors[0].Url).IsEqualTo(new Uri(Url));
    }

    [Test]
    public async Task ATileThePageReusesForAnotherItem_ShowsOnlyThatItemsBadge()
    {
        await _page.LoadAsync(Url, "browse.html");

        // A recycling list (React) points the first tile's links at another item in place.
        await _page.Page.EvaluateAsync("""
            () => {
              const tile = document.querySelectorAll('.JnRpQcV2qgY-')[0];
              for (const link of tile.querySelectorAll('a[href*="filedetails"]')) {
                link.setAttribute('href', 'https://steamcommunity.com/sharedfiles/filedetails/?id=3900000002');
              }
            }
            """);
        await _page.SetStateAsync([], [3900000002]);

        var firstTileBadges = _page.Page.Locator(".JnRpQcV2qgY-").First.Locator(".qmm-badge");
        await Assertions.Expect(firstTileBadges).ToHaveCountAsync(1);
        await Assertions.Expect(firstTileBadges).ToHaveAttributeAsync("data-qmm-id", "3900000002");
        await Assertions.Expect(firstTileBadges).ToHaveTextAsync("– Queued");
    }

    [Test]
    public async Task ATileWhoseLinkThePageRewritesInPlace_IsDrawnAgain_WithoutAStateChange()
    {
        await _page.LoadAsync(Url, "browse.html");
        await Assertions.Expect(Badges).ToHaveCountAsync(3);

        // A recycling list points the first tile's links at another item, changing only their href attributes.
        await _page.Page.EvaluateAsync("""
            () => {
              const tile = document.querySelectorAll('.JnRpQcV2qgY-')[0];
              for (const link of tile.querySelectorAll('a[href*="filedetails"]')) {
                link.setAttribute('href', 'https://steamcommunity.com/sharedfiles/filedetails/?id=3900000002');
              }
            }
            """);

        var firstTileBadges = _page.Page.Locator(".JnRpQcV2qgY-").First.Locator(".qmm-badge");
        await Assertions.Expect(firstTileBadges).ToHaveAttributeAsync("data-qmm-id", "3900000002");
        await Assertions.Expect(firstTileBadges).ToHaveCountAsync(1);
        await firstTileBadges.ClickAsync();
        var message = (await _page.MessagesAsync()).Single();
        await Assert.That(message.Type).IsEqualTo(WorkshopPageMessageType.Add);
        await Assert.That(message.Id).IsEqualTo(3900000002UL);
    }

    [Test]
    public async Task ABadgeThePageRemoves_IsDrawnAgain()
    {
        await _page.LoadAsync(Url, "browse.html");
        await Assertions.Expect(Badges).ToHaveCountAsync(3);

        // A re-render that drops a node it didn't create, and changes nothing else.
        await _page.Page.EvaluateAsync("() => document.querySelector('.qmm-badge').remove()");

        await Assertions.Expect(Badges).ToHaveCountAsync(3);
        await Assertions.Expect(_page.Page.Locator(".JnRpQcV2qgY-").First.Locator(".qmm-badge")).ToHaveCountAsync(1);
    }

    [Test]
    public async Task ABadgeThePageKeepsRemoving_IsDrawnAgainOnlyThreeTimesInARow_UntilThePageChanges()
    {
        // A paused clock, so the count of redraws doesn't depend on how fast the machine is.
        await _page.LoadAsync(Url, "browse.html", pausedClock: true);
        await Assertions.Expect(Badges).ToHaveCountAsync(3);

        // The page removes the first tile's badge now and each time it comes back.
        await _page.Page.EvaluateAsync("""
            () => {
              window.__removals = 0;
              const tile = document.querySelectorAll('.JnRpQcV2qgY-')[0];
              const removeBadge = () => {
                const badge = tile.querySelector('.qmm-badge');
                if (badge) {
                  badge.remove();
                  window.__removals++;
                }
              };
              new MutationObserver(removeBadge).observe(tile, { childList: true });
              removeBadge();
            }
            """);
        await _page.Page.Clock.RunForAsync(10000);
        var removalsBeforePageChange = await _page.Page.EvaluateAsync<int>("window.__removals");

        // A change to the page's own nodes starts the count anew.
        await _page.Page.EvaluateAsync("() => document.querySelector('#root > .Panel').appendChild(document.createElement('div'))");
        await _page.Page.Clock.RunForAsync(10000);
        var removalsAfterPageChange = await _page.Page.EvaluateAsync<int>("window.__removals");

        // The first removal, then three redraws whose badge is removed again.
        await Assert.That(removalsBeforePageChange).IsEqualTo(4);
        // The redraw after the page's change, then three more.
        await Assert.That(removalsAfterPageChange).IsEqualTo(8);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return _page.DisposeAsync();
    }
}