using Microsoft.Playwright;

using QMM.Core.WorkshopBrowser.Models;
using QMM.Tests.WebScript.Support.Services;

namespace QMM.Tests.WebScript.WorkshopScript.WhenShowingDetailPage;

/// <summary>
/// Spec "In-page badges" and "Required items", detail pages: the banner, the hidden Subscribe button and the required
/// items posted to QMM.
/// </summary>
[Arguments("chromium")]
[Arguments("webkit")]
public class ForFixturePage : IAsyncDisposable
{
    private const string Url = "https://steamcommunity.com/sharedfiles/filedetails/?id=3842888790";

    private readonly WorkshopScriptPage _page;

    public ForFixturePage(string browserName)
    {
        _page = new(browserName);
    }

    private ILocator Banner => _page.Page.Locator("#qmm-banner");

    [Test]
    public async Task TheBanner_OffersAddToQueue_AndPostsAnAddMessage()
    {
        await _page.LoadAsync(Url, "detail.html");

        await Assertions.Expect(Banner).ToContainTextAsync("Add to queue");
        await Banner.Locator("button").ClickAsync();

        var message = (await _page.MessagesAsync()).Single(message => message.Type == WorkshopPageMessageType.Add);
        await Assert.That(message.Id).IsEqualTo(3842888790UL);
        await Assert.That(message.Url).IsEqualTo(new Uri(Url));
    }

    [Test]
    public async Task AnIdAfterAnotherParameter_InAnyCase_IsTheItem_AsQmmReadsIt()
    {
        // The rule of IWorkshopUrls.TryGetPageItemId, which the toolbar uses (review AF-C8).
        const string url = "https://steamcommunity.com/sharedfiles/filedetails/?l=english&ID=3842888790";
        await _page.LoadAsync(url, "detail.html");

        await Banner.Locator("button").ClickAsync();

        var message = (await _page.MessagesAsync()).Single(message => message.Type == WorkshopPageMessageType.Add);
        await Assert.That(message.Id).IsEqualTo(3842888790UL);
    }

    [Test]
    public async Task AQueuedItem_OffersRemove()
    {
        await _page.LoadAsync(Url, "detail.html");
        await _page.SetStateAsync([], [3842888790]);

        await Assertions.Expect(Banner).ToContainTextAsync("Queued");
        await Banner.Locator("button").ClickAsync();

        var message = (await _page.MessagesAsync()).Single(message => message.Type == WorkshopPageMessageType.Remove);
        await Assert.That(message.Id).IsEqualTo(3842888790UL);
    }

    [Test]
    public async Task AnInstalledItem_SaysSo_WithoutAButton()
    {
        await _page.LoadAsync(Url, "detail.html");

        await _page.SetStateAsync([3842888790], []);

        await Assertions.Expect(Banner).ToContainTextAsync("Installed");
        await Assertions.Expect(Banner.Locator("button")).ToBeHiddenAsync();
    }

    [Test]
    public async Task SteamsSubscribeButton_IsHidden_NotRemoved()
    {
        await _page.LoadAsync(Url, "detail.html");

        await Assertions.Expect(_page.Page.Locator("#SubscribeItemBtn")).ToHaveCountAsync(1);
        await Assertions.Expect(_page.Page.Locator("#SubscribeItemBtn")).ToBeHiddenAsync();
        await Assertions.Expect(_page.Page.Locator(".game_area_purchase_game")).ToBeHiddenAsync();
        await Assertions.Expect(_page.Page.Locator(".header_installsteam_btn")).ToBeHiddenAsync();
    }

    [Test]
    public async Task TheRequiredItems_ArePosted_WithoutTheAuthorsOtherMods()
    {
        await _page.LoadAsync(Url, "detail.html");

        var message = await _page.WaitForMessageAsync(WorkshopPageMessageType.RequiredItems, TimeSpan.FromSeconds(2));

        await Assert.That(message!.Id).IsEqualTo(3842888790UL);
        await Assert.That(message.RequiredItems!).IsEquivalentTo(
        [
            new WorkshopRequiredItem(3732022272, "Fixture Required One"),
            new WorkshopRequiredItem(3776322157, "Fixture Required Two"),
            new WorkshopRequiredItem(3782563603, "Fixture Required Three"),
        ]);
    }

    [Test]
    public async Task TheRequiredItems_AreFoundByTheirHeading_WhenTheClassesChange()
    {
        await _page.LoadAsync(Url, "detail-required-by-heading.html");

        var message = await _page.WaitForMessageAsync(WorkshopPageMessageType.RequiredItems, TimeSpan.FromSeconds(2));

        await Assert.That(message!.RequiredItems!).IsEquivalentTo([new WorkshopRequiredItem(3732022272, "Fixture Required One")]);
    }

    [Test]
    public async Task APageWithoutRequiredItems_PostsAnEmptyList()
    {
        await _page.LoadAsync(Url, "detail-plain.html");

        var message = await _page.WaitForMessageAsync(WorkshopPageMessageType.RequiredItems, TimeSpan.FromSeconds(2));

        await Assert.That(message!.RequiredItems!).IsEmpty();
        await Assertions.Expect(_page.Page.Locator(".qmm-badge")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task RunningTheScriptAgain_PostsTheRequiredItemsAgain_ButDrawsOneBanner()
    {
        await _page.LoadAsync(Url, "detail.html");

        await _page.RunScriptAsync();

        await Assertions.Expect(Banner).ToHaveCountAsync(1);
        var required = (await _page.MessagesAsync()).Count(message => message.Type == WorkshopPageMessageType.RequiredItems);
        await Assert.That(required).IsEqualTo(2);
    }

    [Test]
    public async Task ABannerThePageRemoves_IsDrawnAgain()
    {
        await _page.LoadAsync(Url, "detail.html");
        await Assertions.Expect(Banner).ToHaveCountAsync(1);

        // A re-render that drops a node it didn't create, and changes nothing else.
        await _page.Page.EvaluateAsync("() => document.getElementById('qmm-banner').remove()");

        await Assertions.Expect(Banner).ToHaveCountAsync(1);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return _page.DisposeAsync();
    }
}