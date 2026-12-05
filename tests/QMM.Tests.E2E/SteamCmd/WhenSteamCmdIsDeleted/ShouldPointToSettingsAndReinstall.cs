using System.Net.Http;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.SteamCmd.WhenSteamCmdIsDeleted;

/// <summary>
/// Scenario S04 (spec "SteamCMD" and "Settings", acceptance test 4): the SteamCMD folder is deleted while QMM runs.
/// Download and install then shows the error dialog with Open settings; Settings' Check SteamCMD reports the missing
/// executable with the reinstall hint, Download SteamCMD bootstraps it again from Valve's CDN, and Check SteamCMD then
/// reports that it works. Needs the network (the Steam Web API, Valve's CDN and SteamCMD).
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldPointToSettingsAndReinstall
{
    private static readonly TimeSpan SteamTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan SteamCmdTimeout = TimeSpan.FromMinutes(10);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    [Timeout(25 * 60 * 1000)]
    public async Task AndWorkAfterTheDownload(CancellationToken cancellationToken)
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        using var http = new HttpClient();
        var steamCmd = await new SteamCmdCache(http).PrepareAsync(Path.Combine(game.Root, "steamcmd"), cancellationToken);
        game.WriteSettings(withSteamCmdStub: false);
        game.SetSetting("steamCmdFolder", steamCmd);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(0);
        await screens.AddToQueueAsync(KnownWorkshopMod.Id);
        await qmm.WaitForAsync($"Queue.Entry.{KnownWorkshopMod.Id}", SteamTimeout);

        Directory.Delete(steamCmd, recursive: true);
        await screens.DownloadQueueAsync();
        var message = await screens.WaitForDialogAsync("SteamCMD");
        await screens.AnswerDialogAsync("Open settings");
        await qmm.WaitForAsync("SettingsWindow");
        await qmm.ClickAsync("Settings.Section.Downloads");

        await qmm.ClickAsync("SteamCmdDownload.Check");
        var status = string.Empty;
        await qmm.WaitUntilAsync(
            async () => (status = await qmm.ReadTextAsync("SteamCmdDownload.Status")).Contains("Download SteamCMD", StringComparison.Ordinal),
            $"Check SteamCMD to report the missing executable with the reinstall hint (it says \"{status}\")");
        await Assert.That(status).Contains("doesn't contain");

        await qmm.ClickAsync("SteamCmdDownload.Download");
        await qmm.WaitUntilAsync(
            async () => (status = await qmm.ReadTextAsync("SteamCmdDownload.Status")).Contains("is ready", StringComparison.Ordinal),
            $"Download SteamCMD to finish (it says \"{status}\")",
            SteamCmdTimeout);
        await qmm.ClickAsync("SteamCmdDownload.Check");
        await qmm.WaitUntilAsync(
            async () => (status = await qmm.ReadTextAsync("SteamCmdDownload.Status")).Contains("works", StringComparison.Ordinal),
            $"Check SteamCMD to report that it works (it says \"{status}\")",
            SteamCmdTimeout);

        await Assert.That(message).Contains("SteamCMD");
        await qmm.ClickAsync("Settings.Save");
        await qmm.WaitGoneAsync("SettingsWindow");
    }
}