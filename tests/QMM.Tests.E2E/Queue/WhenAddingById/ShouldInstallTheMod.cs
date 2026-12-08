using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Queue.WhenAddingById;

/// <summary>
/// Scenario S05, first part (spec "SteamCMD", "Download queue" and "Install path", acceptance tests 5 and 15): with
/// the game folders set but no SteamCMD, the wizard opens on its SteamCMD step's way; Download SteamCMD bootstraps
/// Valve's real SteamCMD (Windows, or Linux with its 32-bit libraries) into the app data folder; Add by ID queues a
/// real Workshop item, and Download installs it into the fake game's mods folder and its load order. Needs the network
/// (Valve's CDN, the Steam Web API and SteamCMD).
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldInstallTheMod
{
    private static readonly TimeSpan SteamCmdTimeout = TimeSpan.FromMinutes(8);
    private static readonly TimeSpan SteamTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(8);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    [Timeout(25 * 60 * 1000)]
    public async Task FromSteamCmd_IntoTheModsFolder(CancellationToken cancellationToken)
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.WriteSettings(withSteamCmdStub: false);
        var qmm = await machine.StartQmmAsync();

        // SteamCMD isn't set up yet, so the wizard opens; its other folders are already valid. Walk to the SteamCMD
        // step first (Welcome, Find your game, Get SteamCMD).
        await qmm.ClickAsync("Wizard.Next", TimeSpan.FromSeconds(60));
        await qmm.ClickAsync("Wizard.Next");
        await qmm.ClickAsync("SteamCmdDownload.Download");
        var status = string.Empty;
        await qmm.WaitUntilAsync(
            async () => (status = await qmm.ReadTextAsync("SteamCmdDownload.Status")).Contains("is ready", StringComparison.Ordinal),
            $"SteamCMD to be ready (the wizard says \"{status}\")",
            SteamCmdTimeout);
        await qmm.ClickAsync("Wizard.Next");
        await qmm.ClickAsync("Wizard.Next");
        await qmm.ClickAsync("Wizard.Finish");
        await qmm.WaitGoneAsync("FirstRunWizard");

        await qmm.ClickAsync("TopBar.AddMod");
        await qmm.ClickAsync("TopBar.AddMod.ById");
        await qmm.TypeAsync("AddById.Input", KnownWorkshopMod.Id);
        await qmm.ClickAsync("AddById.Add");
        await qmm.WaitForAsync($"Queue.Entry.{KnownWorkshopMod.Id}", SteamTimeout);

        // Download stays disabled until the queue has resolved the new entry.
        await qmm.WaitUntilAsync(() => qmm.IsEnabledAsync("Queue.Download"), "Download to be enabled", SteamTimeout);
        await qmm.ClickAsync("Queue.Download");
        await qmm.WaitUntilAsync(
            async () => InstalledFolder(game) is not null && !await qmm.ExistsAsync($"Queue.Entry.{KnownWorkshopMod.Id}"),
            $"{KnownWorkshopMod.Id} to be installed and leave the queue",
            DownloadTimeout);

        var installed = InstalledFolder(game)!;
        await Assert.That(File.Exists(Path.Combine(installed, "modmanifest.json"))).IsTrue();
        await Assert.That(game.ReadModPrefs().Order).IsNotEmpty().Because("an install appends the mod to Order");
        await Assert.That(game.ReadModPrefs().Disabled).IsEquivalentTo(game.ReadModPrefs().Order).Because("a new mod starts inactive");
        await qmm.WaitForAsync($"Library.Mod.{Path.GetFileName(installed)}");
        cancellationToken.ThrowIfCancellationRequested();
    }

    // QMM names the folder "<id> <Title>" by default; match on the ID so a renamed Workshop title doesn't matter.
    private static string? InstalledFolder(FakeGameInstall game) =>
        Directory.EnumerateDirectories(game.ModsFolder, KnownWorkshopMod.Id + "*").FirstOrDefault();
}