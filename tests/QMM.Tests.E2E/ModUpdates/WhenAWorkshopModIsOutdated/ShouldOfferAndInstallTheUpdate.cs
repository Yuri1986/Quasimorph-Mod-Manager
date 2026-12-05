using System.Net.Http;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.ModUpdates.WhenAWorkshopModIsOutdated;

/// <summary>
/// Scenario S08, first part (spec "Mod updates", acceptance tests 7 and 16): a Workshop mod recorded with an old
/// <c>timeUpdated</c> is the only mod in the startup dialog. Not now closes it, the top bar's Updates lists it again,
/// and Update selected reinstalls it through the real SteamCMD into the same folder, keeping the user's
/// <c>config.txt</c>. Needs the network (the Steam Web API and SteamCMD).
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldOfferAndInstallTheUpdate
{
    private const string Folder = KnownWorkshopMod.Id + " Double Backpack Size";
    private const string UniqueModName = "DoubleBackpackSize";
    private static readonly DateTimeOffset OldVersion = new(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan SteamTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(10);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    [Timeout(20 * 60 * 1000)]
    public async Task AndKeepTheConfigFile(CancellationToken cancellationToken)
    {
        using var http = new HttpClient();
        var steamCmd = await new SteamCmdCache(http).PrepareAsync(cancellationToken: cancellationToken);
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        var folder = game.AddMod(Folder, UniqueModName);
        var config = Path.Combine(folder, "config.txt");
        File.WriteAllText(config, "kept");
        game.AddMod("E2E Manual", "QMM_E2E_Manual");
        game.RecordWorkshopInstall(Folder, UniqueModName, ulong.Parse(KnownWorkshopMod.Id, System.Globalization.CultureInfo.InvariantCulture), OldVersion);
        game.WriteSettings(withSteamCmdStub: false);
        game.SetSetting("steamCmdFolder", steamCmd);
        game.SetSetting("checkModUpdatesOnStartup", true);
        var qmm = await machine.StartQmmAsync();

        await qmm.WaitForAsync("ModUpdates.Item1", SteamTimeout);
        await Assert.That(await qmm.ExistsAsync("ModUpdates.Item2")).IsFalse().Because("only the outdated mod is listed");
        await qmm.ClickAsync("ModUpdates.NotNow");
        await qmm.WaitGoneAsync("ModUpdates.List");
        await Assert.That(File.Exists(Path.Combine(folder, "modmanifest.json"))).IsTrue();

        await qmm.ClickAsync("TopBar.Updates");
        await qmm.WaitForAsync("ModUpdates.Item1", SteamTimeout);
        await qmm.ClickAsync("ModUpdates.UpdateSelected");
        // The new files appear in the folder midway through the safe swap, while the old version still sits next to it
        // as "<folder>.qmm-old" on its way to the trash and config.txt isn't copied back yet. The installer records the
        // new version in state.json only after the swap, so that is the end of the update.
        await qmm.WaitUntilAsync(
            () => Task.FromResult(HasModFiles(folder) && RecordsNewVersion(game.AppDataFolder)),
            "Update selected to reinstall the mod from the Workshop and record the new version",
            DownloadTimeout);

        await Assert.That(File.ReadAllText(config)).IsEqualTo("kept").Because("an update keeps the user's own files");
        await Assert.That(Directory.EnumerateDirectories(game.ModsFolder, KnownWorkshopMod.Id + "*")).Count().IsEqualTo(1).Because("an update never renames or duplicates the folder");
    }

    private static bool RecordsNewVersion(string appDataFolder)
    {
        try
        {
            return !File.ReadAllText(Path.Combine(appDataFolder, "state.json")).Contains("2020-01-01", StringComparison.Ordinal);
        }
        catch (IOException)
        {
            // QMM is writing the file right now.
            return false;
        }
    }

    // The fake mod holds only its manifest and config.txt; the real one brings its assembly.
    private static bool HasModFiles(string folder) =>
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Any(file => Path.GetFileName(file) is not ("modmanifest.json" or "config.txt"));
}