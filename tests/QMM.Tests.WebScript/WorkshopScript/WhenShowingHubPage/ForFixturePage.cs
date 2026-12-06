using Microsoft.Playwright;

using QMM.Tests.WebScript.Support.Services;

namespace QMM.Tests.WebScript.WorkshopScript.WhenShowingHubPage;

/// <summary>
/// Spec "In-page badges", the React hub: tiles without stable classes (and in a <c>.Panel</c>), and re-renders picked
/// up by the debounced observer without the badges triggering it.
/// </summary>
[Arguments("chromium")]
[Arguments("webkit")]
public class ForFixturePage : IAsyncDisposable
{
    private const string Url = "https://steamcommunity.com/app/2059170/workshop/";

    private readonly WorkshopScriptPage _page;

    public ForFixturePage(string browserName)
    {
        _page = new(browserName);
    }

    private ILocator Badges => _page.Page.Locator(".qmm-badge");

    [Test]
    public async Task EveryTile_GetsOneBadge()
    {
        await _page.LoadAsync(Url, "hub.html");

        await Assertions.Expect(Badges).ToHaveCountAsync(3);
        await Assertions.Expect(_page.Page.Locator("._1Tile > .qmm-badge")).ToHaveCountAsync(2);
        await Assertions.Expect(_page.Page.Locator(".Panel > .qmm-badge")).ToHaveCountAsync(1);
    }

    // Steam's own buttons can't close it on these pages (their request to the store is blocked by the page's
    // Content-Security-Policy), so the script hides it; other dialogs stay.
    [Test]
    public async Task TheCookieBanner_IsHidden_AndOtherDialogsAreNot()
    {
        await _page.LoadAsync(Url, "hub.html");

        await Assertions.Expect(_page.Page.Locator("dialog._8Banner")).ToBeHiddenAsync();
        await Assertions.Expect(_page.Page.Locator("#otherDialog")).ToBeVisibleAsync();
    }

    [Test]
    public async Task ATileAddedLater_GetsABadge_AfterTheObserverRuns()
    {
        await _page.LoadAsync(Url, "hub.html");

        await _page.Page.EvaluateAsync("window.qmmFixtureAddTile()");

        await Assertions.Expect(Badges).ToHaveCountAsync(4);
        await Assertions.Expect(_page.Page.Locator("[data-qmm-tile='3281579458'] .qmm-badge")).ToHaveTextAsync("Add");
    }

    [Test]
    public async Task TheBadges_DontKeepTheObserverBusy()
    {
        await _page.LoadAsync(Url, "hub.html");
        await _page.SetStateAsync([3776322157], [3780078201]);
        await _page.Page.EvaluateAsync("""
            window.__qmmDomChanges = 0;
            new MutationObserver(function (records) { window.__qmmDomChanges += records.length; })
              .observe(document.body, { childList: true, subtree: true });
            """);

        await Task.Delay(1500);

        await Assert.That(await _page.Page.EvaluateAsync<int>("window.__qmmDomChanges")).IsEqualTo(0);
        await Assertions.Expect(Badges).ToHaveCountAsync(3);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return _page.DisposeAsync();
    }
}