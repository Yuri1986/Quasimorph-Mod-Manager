using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Queue.WhenDoubleClickingAQueueEntry;

/// <summary>
/// Issue 22 (report 119): double-clicking a queue entry in the main window opens the Workshop browser on that item.
/// Needs the network (Add by ID asks the Steam Web API).
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldOpenItsPage
{
    private static readonly TimeSpan SteamTimeout = TimeSpan.FromMinutes(2);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    [Category("WebView2")]
    [Category("Windows")]
    [RunOn(OS.Windows)]
    public async Task InTheWorkshopBrowser()
    {
        using var game = new FakeGameInstall();
        game.WriteSettings(withSteamCmdStub: true);
        using var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), game.AppDataFolder);

        await qmm.ClickAsync("TopBar.AddMod");
        await qmm.ClickAsync("TopBar.AddMod.ById");
        await qmm.TypeAsync("AddById.Input", KnownWorkshopMod.Id);
        await qmm.ClickAsync("AddById.Add");
        await qmm.FindAsync($"Queue.Entry.{KnownWorkshopMod.Id}", SteamTimeout);

        await qmm.DoubleClickAsync($"Queue.Entry.{KnownWorkshopMod.Id}");

        await qmm.FindAsync("WorkshopBrowser");
        await qmm.WaitUntilAsync(
            () => qmm.ReadTexts("WorkshopBrowser.Address").Any(address => address.Contains(KnownWorkshopMod.Id, StringComparison.Ordinal)),
            "the browser to open on the queued item",
            SteamTimeout);
    }
}