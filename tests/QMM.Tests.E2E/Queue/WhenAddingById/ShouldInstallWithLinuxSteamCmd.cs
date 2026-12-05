using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Queue.WhenAddingById;

/// <summary>
/// Linux confirmation flow 2 (plan 130, spec "SteamCMD" on Linux): the wizard's Download SteamCMD bootstraps Valve's
/// real Linux SteamCMD (with its 32-bit libraries, which the job installs), and Add by ID installs a real Workshop
/// item into the fake game's mods folder. The Linux twin of <see cref="ShouldInstallTheMod" />. Needs the network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldInstallWithLinuxSteamCmd
{
    private static readonly TimeSpan SteamCmdTimeout = TimeSpan.FromMinutes(8);
    private static readonly TimeSpan SteamTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(8);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    [Category("LinuxConfirmation")]
    [RunOn(OS.Linux)]
    [Timeout(25 * 60 * 1000)]
    public async Task OnLinux(CancellationToken cancellationToken)
    {
        using var rig = new LinuxConfirmationRig();
        rig.WriteSettings(withSteamCmdStub: false);
        await rig.StartAsync();

        // SteamCMD isn't set up yet, so the wizard opens; its other folders are already valid. AT-SPI only exposes the
        // current step, so walk to the SteamCMD step first (Welcome, Find your game, Get SteamCMD).
        await rig.Desktop.ClickAsync("Wizard.Next", TimeSpan.FromSeconds(60));
        await rig.Desktop.ClickAsync("Wizard.Next");
        await rig.Desktop.ClickAsync("SteamCmdDownload.Download");
        var status = string.Empty;
        await AtSpiDesktop.WaitUntilAsync(
            async () => (status = await rig.Desktop.ReadTextAsync("SteamCmdDownload.Status")).Contains("is ready", StringComparison.Ordinal),
            $"SteamCMD to be ready (the wizard says \"{status}\")",
            SteamCmdTimeout);
        await rig.Desktop.ClickAsync("Wizard.Next");
        await rig.Desktop.ClickAsync("Wizard.Next");
        await rig.Desktop.ClickAsync("Wizard.Finish");
        await AtSpiDesktop.WaitUntilAsync(async () => await rig.Desktop.TryFindAsync("FirstRunWizard") is null, "the wizard to close");

        await rig.Desktop.ClickAsync("TopBar.AddMod");
        await rig.Desktop.ClickAsync("TopBar.AddMod.ById");
        await rig.Desktop.TypeAsync("AddById.Input", KnownWorkshopMod.Id);
        await rig.Desktop.ClickAsync("AddById.Add");
        await rig.Desktop.FindAsync($"Queue.Entry.{KnownWorkshopMod.Id}", SteamTimeout);

        // Download stays disabled until the queue has resolved the new entry; AT-SPI refuses a click on it before.
        await AtSpiDesktop.WaitUntilAsync(() => rig.Desktop.IsEnabledAsync("Queue.Download"), "Download to be enabled", SteamTimeout);
        await rig.Desktop.ClickAsync("Queue.Download");
        await AtSpiDesktop.WaitUntilAsync(
            async () => InstalledFolder(rig.Game) is not null && await rig.Desktop.TryFindAsync($"Queue.Entry.{KnownWorkshopMod.Id}") is null,
            $"{KnownWorkshopMod.Id} to be installed and leave the queue",
            DownloadTimeout);

        var installed = InstalledFolder(rig.Game)!;
        await Assert.That(File.Exists(Path.Combine(installed, "modmanifest.json"))).IsTrue();
        await Assert.That(rig.Game.ReadModPrefs().Order).IsNotEmpty().Because("an install appends the mod to Order");
        cancellationToken.ThrowIfCancellationRequested();
    }

    private static string? InstalledFolder(FakeGameInstall game) =>
        Directory.EnumerateDirectories(game.ModsFolder, KnownWorkshopMod.Id + "*").FirstOrDefault();
}