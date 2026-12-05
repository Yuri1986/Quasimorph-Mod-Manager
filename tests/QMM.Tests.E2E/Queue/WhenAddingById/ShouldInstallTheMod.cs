using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Queue.WhenAddingById;

/// <summary>
/// Flow 2 (spec "SteamCMD", "Download queue", acceptance tests 1 (bootstrap) and 5): with the game folders set but no
/// SteamCMD, the wizard opens; Download SteamCMD bootstraps Valve's real SteamCMD into the app data folder; Mods → Add
/// by ID queues a real Workshop item, and Download installs it into the fake game's mods folder and its load order.
/// Needs the network (Valve's CDN, the Steam Web API and SteamCMD), like the Live tests.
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
    [RunOn(OS.Windows)]
    [Timeout(25 * 60 * 1000)]
    public async Task FromSteamCmd_IntoTheModsFolder(CancellationToken cancellationToken)
    {
        using var game = new FakeGameInstall();
        game.WriteSettings(withSteamCmdStub: false);
        using var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), game.AppDataFolder);

        // SteamCMD isn't set up yet, so the wizard opens; its other folders are already valid. UI Automation only exposes
        // the current step, so walk to the SteamCMD step first (Welcome, Find your game, Get SteamCMD).
        await qmm.ClickAsync("Wizard.Next");
        await qmm.ClickAsync("Wizard.Next");
        await qmm.ClickAsync("SteamCmdDownload.Download");
        var status = await qmm.FindAsync("SteamCmdDownload.Status");
        try
        {
            await qmm.WaitUntilAsync(
                () => status.Text.Contains("is ready", StringComparison.Ordinal),
                "SteamCMD to be ready",
                SteamCmdTimeout);
        }
        catch (TimeoutException exception)
        {
            throw new TimeoutException($"{exception.Message} The wizard says: \"{status.Text}\"", exception);
        }
        await qmm.ClickAsync("Wizard.Next");
        await qmm.ClickAsync("Wizard.Next");
        await qmm.ClickAsync("Wizard.Finish");
        await qmm.WaitUntilAsync(() => qmm.TryFind("FirstRunWizard") is null, "the wizard to close");

        await qmm.ClickAsync("TopBar.AddMod");
        await qmm.ClickAsync("TopBar.AddMod.ById");
        await qmm.TypeAsync("AddById.Input", KnownWorkshopMod.Id);
        await qmm.ClickAsync("AddById.Add");
        await qmm.FindAsync($"Queue.Entry.{KnownWorkshopMod.Id}", SteamTimeout);

        // Download stays disabled until the queue has resolved the new entry.
        var download = await qmm.FindAsync("Queue.Download");
        await qmm.WaitUntilAsync(() => download.Enabled, "Download to be enabled", SteamTimeout);
        qmm.Click(download);
        string? installed = null;
        await qmm.WaitUntilAsync(
            () => (installed = InstalledFolder(game)) is not null && qmm.TryFind($"Queue.Entry.{KnownWorkshopMod.Id}") is null,
            $"{KnownWorkshopMod.Id} to be installed and leave the queue",
            DownloadTimeout);

        var manifest = Path.Combine(installed!, "modmanifest.json");
        await Assert.That(File.Exists(manifest)).IsTrue();
        await Assert.That(game.ReadModPrefs().Order).IsNotEmpty().Because("an install appends the mod to Order");
        await qmm.FindAsync($"Library.Mod.{Path.GetFileName(installed)}");
        cancellationToken.ThrowIfCancellationRequested();
    }

    // QMM names the folder "<id> <Title>" by default; match on the ID so a renamed Workshop title doesn't matter.
    private static string? InstalledFolder(FakeGameInstall game) =>
        Directory.EnumerateDirectories(game.ModsFolder, KnownWorkshopMod.Id + "*").FirstOrDefault();
}