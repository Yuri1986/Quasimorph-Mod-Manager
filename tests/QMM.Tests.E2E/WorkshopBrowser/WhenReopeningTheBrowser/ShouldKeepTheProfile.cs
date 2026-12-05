using OpenQA.Selenium;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.WorkshopBrowser.WhenReopeningTheBrowser;

/// <summary>
/// Issue 22 (report 119): a choice made on Steam's pages before (the age gate, the language) is remembered after the
/// browser window closes and opens again, because the WebView2 profile in <c>&lt;AppData&gt;/webview</c> keeps
/// Steam's cookies. A cookie set on the Workshop page stands in for that choice. Needs the network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldKeepTheProfile
{
    private const string Cookie = "qmm_e2e_choice";

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    [Category("WebView2")]
    [RunOn(OS.Windows)]
    public async Task AcrossClosingAndReopening()
    {
        using var game = new FakeGameInstall();
        game.WriteSettings(withSteamCmdStub: true);
        using var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), game.AppDataFolder);
        await using var pages = new WebView2Pages(new SystemEnvironment(), qmm.DescribeScreen);

        await qmm.ClickAsync("TopBar.Workshop");
        var page = await pages.WaitForPageAsync("steamcommunity.com");
        await page.EvaluateAsync($"() => document.cookie = '{Cookie}=1; max-age=3600; path=/'");

        // Close the browser window as a user does, then open it again from the main window.
        await qmm.ClickAsync("WorkshopBrowser.Address");
        qmm.PressKeys(Keys.Alt + Keys.F4 + Keys.Alt);
        await qmm.WaitUntilAsync(() => qmm.TryFind("WorkshopBrowser") is null, "the browser window to close");
        await pages.DisconnectAsync();
        await qmm.ClickAsync("TopBar.Workshop");

        page = await pages.WaitForPageAsync("steamcommunity.com");
        await Assert.That(await page.EvaluateAsync<string>("() => document.cookie")).Contains($"{Cookie}=1");
    }
}