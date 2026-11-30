using OpenQA.Selenium;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.WorkshopBrowser.WhenAddingThePageToTheQueue;

/// <summary>
/// Flow 4 (spec "Workshop browser", acceptance test 12): Mods → Open Workshop browser shows the real Workshop in
/// WebView2; going to a mod's page in the address bar enables Add to queue, which queues it. It only queues, so the
/// SteamCMD stub is enough. Needs the network (steamcommunity.com and the Steam Web API).
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldQueueTheItem
{
    private static readonly TimeSpan PageTimeout = TimeSpan.FromMinutes(1);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    [RunOn(OS.Windows)]
    public async Task FromTheModsPage()
    {
        using var game = new FakeGameInstall();
        game.WriteSettings(withSteamCmdStub: true);
        using var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), game.AppDataFolder);

        await qmm.ClickAsync("Menu.Mods");
        await qmm.ClickAsync("Menu.Mods.OpenWorkshopBrowser");
        await qmm.FindAsync("WorkshopBrowser");
        await Assert.That(qmm.TryFind("WorkshopBrowser.EngineMissing")?.Text).IsNull()
            .Because("windows-latest has the WebView2 Runtime");

        await qmm.TypeAsync("WorkshopBrowser.Address", KnownWorkshopMod.Page);
        qmm.PressKeys(Keys.Enter);
        var addToQueue = await qmm.FindAsync("WorkshopBrowser.AddToQueue");
        await qmm.WaitUntilAsync(() => addToQueue.Enabled, "the mod's page to load and enable Add to queue", PageTimeout);
        addToQueue.Click();

        await qmm.FindAsync($"Queue.Entry.{KnownWorkshopMod.Id}", PageTimeout);
        await Assert.That(File.ReadAllText(Path.Combine(game.AppDataFolder, "queue.json"))).Contains(KnownWorkshopMod.Id);
    }
}