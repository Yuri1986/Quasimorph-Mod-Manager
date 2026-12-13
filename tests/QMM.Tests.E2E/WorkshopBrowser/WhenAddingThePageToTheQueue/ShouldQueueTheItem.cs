using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.WorkshopBrowser.WhenAddingThePageToTheQueue;

/// <summary>
/// Scenario S19, shared part (spec "Workshop browser", acceptance test 12): Workshop opens the browser with the web
/// view (WebView2 on Windows, WebKitGTK on Linux) rather than the "engine missing" note; going to a mod's page in the
/// address bar enables the toolbar's Add to queue, which queues it. It only queues, so the SteamCMD stub is enough.
/// Needs the network (steamcommunity.com and the Steam Web API).
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldQueueTheItem
{
    private static readonly TimeSpan PageTimeout = TimeSpan.FromMinutes(1);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    public async Task FromTheModsPage()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();

        await qmm.ClickAsync("TopBar.Workshop");
        await qmm.WaitForAsync("WorkshopBrowser");
        await Assert.That(await qmm.ExistsAsync("WorkshopBrowser.EngineMissing")).IsFalse()
            .Because("the runner has the web engine, so the browser should show the page, not the install note");

        // The start page's own navigation rewrites the address bar; type only once it shows the start page, or the
        // typed address is replaced before Enter reaches it.
        await qmm.WaitUntilAsync(
            async () => (await qmm.ReadTextAsync("WorkshopBrowser.Address")).Length > 0,
            "the start page's address in the address bar",
            PageTimeout);
        // A slow start page can still redirect after the address shows, replacing the typed address; type it again
        // every 15 s until the mod's page is the one showing.
        // Each read through the driver can take a second, and the page can change between two reads. Once, the
        // address read still showed the start page, the mod's page loaded, and the next read found Add to queue
        // enabled, so the wait ended on an old address (Release run 49172935570). So a pass ends the wait only when
        // it sees the mod's address, then an enabled Add to queue, then the mod's address again.
        var address = string.Empty;
        TimeSpan? typedAt = null;
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        await qmm.WaitUntilAsync(
            async () =>
            {
                address = await qmm.ReadTextAsync("WorkshopBrowser.Address");
                if (!address.Contains(KnownWorkshopMod.Id, StringComparison.Ordinal))
                {
                    if (typedAt is null || stopwatch.Elapsed - typedAt > TimeSpan.FromSeconds(15))
                    {
                        await qmm.TypeAsync("WorkshopBrowser.Address", KnownWorkshopMod.Page);
                        await qmm.PressEnterAsync("WorkshopBrowser.Address");
                        typedAt = stopwatch.Elapsed;
                    }

                    return false;
                }

                if (!await qmm.IsEnabledAsync("WorkshopBrowser.AddToQueue"))
                {
                    return false;
                }

                address = await qmm.ReadTextAsync("WorkshopBrowser.Address");
                return address.Contains(KnownWorkshopMod.Id, StringComparison.Ordinal);
            },
            "the mod's page to load and enable Add to queue",
            PageTimeout * 2);
        await Assert.That(address).Contains(KnownWorkshopMod.Id);
        await qmm.ClickAsync("WorkshopBrowser.AddToQueue");

        await qmm.WaitForAsync($"Queue.Entry.{KnownWorkshopMod.Id}", PageTimeout);
        await Assert.That(File.ReadAllText(Path.Combine(game.AppDataFolder, "queue.json"))).Contains(KnownWorkshopMod.Id);
    }
}