using Microsoft.Playwright;

using QMM.Tests.WebScript.Support.Services;

namespace QMM.Tests.WebScript.WorkshopScript.WhenShowingServerRenderedPage;

/// <summary>
/// Spec "In-page badges": on a page Steam renders on the server, the script adds nothing inside React's markup until
/// React has hydrated it. A badge added earlier made hydration fail, which left the cookie banner's "Accept all" and
/// "Reject all" without click handlers.
/// </summary>
[Arguments("chromium")]
[Arguments("webkit")]
public class ForFixturePage(string browserName) : IAsyncDisposable
{
    private const string Url = "https://steamcommunity.com/app/2059170/workshop/";

    private readonly WorkshopScriptPage _page = new(browserName);

    private ILocator Badges => _page.Page.Locator(".qmm-badge");

    [Test]
    public async Task BeforeHydration_NothingIsAddedInsideTheMarkup()
    {
        await _page.LoadAsync(Url, "hub-server-rendered.html");
        await _page.SetStateAsync([], []);

        await Task.Delay(1500);

        await Assert.That(await _page.Page.EvaluateAsync<int>("window.qmmFixtureAddedBeforeHydration")).IsEqualTo(0);
        await Assertions.Expect(Badges).ToHaveCountAsync(0);
    }

    [Test]
    public async Task AfterHydration_EveryTileGetsOneBadge()
    {
        await _page.LoadAsync(Url, "hub-server-rendered.html");

        await _page.Page.EvaluateAsync("window.qmmFixtureHydrate()");

        await Assertions.Expect(Badges).ToHaveCountAsync(2);
        await Assert.That(await _page.Page.EvaluateAsync<int>("window.qmmFixtureAddedBeforeHydration")).IsEqualTo(0);
    }

    [Test]
    public async Task TheStyle_AddsNoNodeToTheHead()
    {
        await _page.LoadAsync(Url, "hub-server-rendered.html");
        await _page.Page.EvaluateAsync("window.qmmFixtureHydrate()");
        await Assertions.Expect(Badges).ToHaveCountAsync(2);

        await Assertions.Expect(_page.Page.Locator("#qmm-style")).ToHaveCountAsync(0);
        await Assert.That(await _page.Page.EvaluateAsync<string>(
            "getComputedStyle(document.querySelector('.qmm-badge')).position")).IsEqualTo("absolute");
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return _page.DisposeAsync();
    }
}