using System.Net.Http;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.ModUpdates.WhenTheBaselineIsUnknown;

/// <summary>
/// Scenario S08, second part (spec "Mod updates", acceptance test 17): an untracked <c>"&lt;id&gt;"</c> folder has an
/// unknown baseline, so the startup check lists nothing. More → Sync all unknown reinstalls it through the real
/// SteamCMD, and the details panel then shows "Up to date". Needs the network (the Steam Web API and SteamCMD).
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldSyncItFirst
{
    private const string Folder = KnownWorkshopMod.Id;
    private const string UniqueModName = "DoubleBackpackSize";
    private static readonly TimeSpan SteamTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(10);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    [Timeout(20 * 60 * 1000)]
    public async Task AndThenShowItUpToDate(CancellationToken cancellationToken)
    {
        using var http = new HttpClient();
        var steamCmd = await new SteamCmdCache(http).PrepareAsync(cancellationToken: cancellationToken);
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod(Folder, UniqueModName);
        game.WriteSettings(withSteamCmdStub: false);
        game.SetSetting("steamCmdFolder", steamCmd);
        game.SetSetting("checkModUpdatesOnStartup", true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(1);

        // The startup check asks Steam (only for bans here) and lists nothing; the log records when it is done.
        await qmm.WaitUntilAsync(
            () => Task.FromResult(new QmmLogReader(game.AppDataFolder).Tail().Contains("mods for updates", StringComparison.Ordinal)),
            "the startup mod update check to finish",
            SteamTimeout);
        await Assert.That(await qmm.ExistsAsync("ModUpdates.List")).IsFalse().Because("an unknown baseline is never offered as an update");

        await screens.ClickMoreAsync("More.SyncAllUnknown");
        await screens.WaitForDialogAsync("unknown baseline");
        await screens.AnswerDialogAsync("Sync");
        await qmm.WaitUntilAsync(
            () => Task.FromResult(File.Exists(Path.Combine(game.AppDataFolder, "state.json"))
                && File.ReadAllText(Path.Combine(game.AppDataFolder, "state.json")).Contains("timeUpdated\": \"", StringComparison.Ordinal)),
            "Sync to record the installed Workshop version",
            DownloadTimeout);

        await qmm.SelectRowAsync($"Library.Mod.{Folder}", TimeSpan.FromSeconds(60));
        await qmm.WaitUntilAsync(
            async () => (await qmm.ReadTextAsync("Details.Version")).StartsWith("Up to date", StringComparison.Ordinal),
            "the details panel to show the synced mod as up to date");
    }
}