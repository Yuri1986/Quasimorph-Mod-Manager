using System.Diagnostics;

using Microsoft.Playwright;

using OpenQA.Selenium;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.WorkshopBrowser.WhenBrowsingInWebView2;

/// <summary>
/// Issues 22 and 23 (spec test 12, report 119) inside QMM's real WebView2 window, through Playwright over CDP: the
/// browser gets its profile in <c>&lt;AppData&gt;/webview</c>; the start page shows QMM's badges on the tiles, and a
/// badge's Add puts the mod in QMM's queue and turns the badge to queued; opening a mod from the page (Steam's History
/// API) moves the address bar along and enables Add to queue, and the detail page shows QMM's banner instead of
/// Steam's Subscribe button. Needs the network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldRunThePageScript
{
    private static readonly TimeSpan PageTimeout = TimeSpan.FromMinutes(1);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    [Category("WebView2")]
    [Category("Windows")]
    [RunOn(OS.Windows)]
    public async Task OnTheStartPage_AndADetailPage()
    {
        using var game = new FakeGameInstall();
        game.WriteSettings(withSteamCmdStub: true);
        using var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), game.AppDataFolder);
        await using var pages = new WebView2Pages(new SystemEnvironment(), qmm.DescribeScreen);

        await qmm.ClickAsync("TopBar.Workshop");
        await qmm.FindAsync("WorkshopBrowser");
        var page = await pages.WaitForPageAsync("steamcommunity.com");
        await Assert.That(Directory.EnumerateFileSystemEntries(Path.Combine(game.AppDataFolder, "webview")).Any()).IsTrue()
            .Because("the WebView2 profile belongs in <AppData>/webview");

        // Two mods from the start page's tiles, through the badges QMM's page script adds.
        var badges = page.Locator(".qmm-badge:not([data-qmm-status='installed']):not([data-qmm-status='queued'])");
        await Assertions.Expect(badges.First).ToBeVisibleAsync(new() { Timeout = (float)PageTimeout.TotalMilliseconds });
        // Take the ids first and click each badge by its id: a clicked badge turns "queued" and leaves the filtered
        // list, so positions shift under a loop over Nth(i).
        var ids = await WaitForBadgeIdsAsync(badges, 2);
        // One at a time, so a failure names the badge that didn't work. QMM runs a second Add after the first one
        // (guard, Steam details, required items) finishes; it used to drop it, which failed this flow whenever the
        // first tile's required-items check was still running when the second badge was clicked.
        foreach (var id in ids)
        {
            await page.Locator($".qmm-badge[data-qmm-id='{id}']").First.ClickAsync();
            await qmm.WaitUntilAsync(
                () => DeclineRequiredItems(qmm) | qmm.TryFind($"Queue.Entry.{id}") is not null,
                $"Queue.Entry.{id} to appear",
                PageTimeout);
        }

        await Assert.That(ids.Count).IsEqualTo(2).Because("the start page should show at least two mods with badges");
        foreach (var id in ids)
        {
            await qmm.FindAsync($"Queue.Entry.{id}", PageTimeout);
            await Assertions.Expect(page.Locator($".qmm-badge[data-qmm-id='{id}']").First)
                .ToHaveAttributeAsync("data-qmm-status", "queued", new() { Timeout = (float)PageTimeout.TotalMilliseconds });
        }

        // Open a mod from the page the way a user does; Steam navigates with the History API on the hub.
        var link = page.Locator("[data-qmm-tile] a[href*='filedetails']").First;
        await link.ClickAsync();
        await page.WaitForURLAsync("**/filedetails/**", new() { Timeout = (float)PageTimeout.TotalMilliseconds });
        var detailId = new Uri(page.Url).Query.Split(['?', '&'], StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=')).First(pair => pair[0] == "id")[1];
        await qmm.WaitUntilAsync(
            () => qmm.ReadTexts("WorkshopBrowser.Address").Any(address => address.Contains(detailId, StringComparison.Ordinal)),
            "the address bar to follow the page",
            PageTimeout);
        var addToQueue = await qmm.FindAsync("WorkshopBrowser.AddToQueue");
        await qmm.WaitUntilAsync(
            () => DeclineRequiredItems(qmm) | addToQueue.Enabled,
            "Add to queue to be enabled on the detail page",
            PageTimeout);
        await Assertions.Expect(page.Locator("#qmm-banner")).ToBeVisibleAsync(new() { Timeout = (float)PageTimeout.TotalMilliseconds });
        await Assertions.Expect(page.Locator("#SubscribeItemBtn")).ToBeHiddenAsync();
    }

    // Steam's start page renders its tiles again after the first badges appear (the page script then draws them
    // again), so a single read right after the first badge was visible could find none; the test failed with
    // "found 0". Reads until there are enough distinct ids or the page timeout passes.
    private static async Task<List<string>> WaitForBadgeIdsAsync(ILocator badges, int count)
    {
        var stopwatch = Stopwatch.StartNew();
        while (true)
        {
            var ids = (await badges.EvaluateAllAsync<string[]>("badges => badges.map(badge => badge.dataset.qmmId)"))
                .Where(id => !string.IsNullOrEmpty(id))
                .Distinct(StringComparer.Ordinal)
                .Take(count)
                .ToList();
            if (ids.Count >= count || stopwatch.Elapsed > PageTimeout)
            {
                return ids;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }
    }

    // The start page's tiles change every week; one that needs other Workshop items opens the "Required items" offer,
    // which holds the next Add (and the toolbar) until it is answered. Required items have their own flow
    // (ShouldOfferToQueueThem), so this one answers "Not now". Always false, so it can be or-ed into a wait.
    private static bool DeclineRequiredItems(QmmSession qmm)
    {
        try
        {
            if (qmm.TryFind("Dialog.Message")?.Text.Contains("Queue them too?", StringComparison.Ordinal) == true)
            {
                qmm.TryFind("Dialog.Button2")?.Click();
            }
        }
        catch (WebDriverException)
        {
            // The dialog closed meanwhile; the wait polls again.
        }

        return false;
    }
}