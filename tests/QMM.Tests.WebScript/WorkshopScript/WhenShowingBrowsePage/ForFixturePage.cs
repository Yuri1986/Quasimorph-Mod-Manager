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
public class ForFixturePage(string browserName) : IAsyncDisposable
{
    private const string Url = "https://steamcommunity.com/workshop/browse/?appid=2059170";

    private readonly WorkshopScriptPage _page = new(browserName);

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
        await Assert.That(message.Type).IsEqualTo(WorkshopPageMessage.AddType);
        await Assert.That(message.Id).IsEqualTo(3847706889UL);
        await Assert.That(message.Title).IsEqualTo("Fixture Mod Three");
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
        await Assert.That(message.Type).IsEqualTo(WorkshopPageMessage.RemoveType);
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
        await Assert.That(await _page.Page.EvaluateAsync<int>(
            "Array.prototype.filter.call(document.adoptedStyleSheets, function (s) { return s.qmm; }).length"
                + " + document.querySelectorAll('#qmm-style').length")).IsEqualTo(1);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return _page.DisposeAsync();
    }
}