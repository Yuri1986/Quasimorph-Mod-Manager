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
        await qmm.TypeAsync("WorkshopBrowser.Address", KnownWorkshopMod.Page);
        await qmm.PressEnterAsync("WorkshopBrowser.Address");
        var address = string.Empty;
        await qmm.WaitUntilAsync(
            async () =>
            {
                address = await qmm.ReadTextAsync("WorkshopBrowser.Address");
                return await qmm.IsEnabledAsync("WorkshopBrowser.AddToQueue");
            },
            $"the mod's page to load and enable Add to queue (the address bar shows \"{address}\")",
            PageTimeout);
        await qmm.ClickAsync("WorkshopBrowser.AddToQueue");

        await qmm.WaitForAsync($"Queue.Entry.{KnownWorkshopMod.Id}", PageTimeout);
        await Assert.That(File.ReadAllText(Path.Combine(game.AppDataFolder, "queue.json"))).Contains(KnownWorkshopMod.Id);
    }
}