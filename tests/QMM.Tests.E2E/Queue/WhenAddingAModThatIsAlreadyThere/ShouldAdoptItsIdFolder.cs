using System.Net.Http;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Queue.WhenAddingAModThatIsAlreadyThere;

/// <summary>
/// Scenario S07, Workshop part (spec "Install path" steps 3.2 and 4, acceptance test 6): with an untracked
/// <c>3469678797</c> folder and a manual <c>MCM</c> folder holding Mod Configuration Menu's UniqueModName, adding
/// <c>3469678797</c> installs into the ID folder (adopting it), and the duplicate check names <c>MCM</c>. Keep both
/// installs anyway, and the library's duplicate warning names both folders. Needs the network (the Steam Web API and
/// the real SteamCMD).
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldAdoptItsIdFolder
{
    private const string Manual = "MCM";
    private const string Id = "3469678797";
    private const string UniqueModName = "Crynano_ModConfigMenu";
    private static readonly TimeSpan SteamTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(10);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    [Timeout(20 * 60 * 1000)]
    public async Task AndNameTheManualCopyAsADuplicate(CancellationToken cancellationToken)
    {
        using var http = new HttpClient();
        var steamCmd = await new SteamCmdCache(http).PrepareAsync(cancellationToken: cancellationToken);
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod(Manual, UniqueModName);
        var idFolder = game.AddCopy(Id, UniqueModName);
        game.WriteSettings(withSteamCmdStub: false);
        game.SetSetting("steamCmdFolder", steamCmd);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await qmm.WaitForAsync($"Library.Mod.{Id}", TimeSpan.FromSeconds(60));

        await screens.AddToQueueAsync(Id);
        await qmm.WaitForAsync($"Queue.Entry.{Id}", SteamTimeout);
        await screens.DownloadQueueAsync();
        var question = await screens.WaitForDialogAsync("Replace sends them to the trash", DownloadTimeout);
        await screens.AnswerDialogAsync("Keep both");
        await qmm.WaitUntilAsync(
            async () => HasModFiles(idFolder) && !await qmm.ExistsAsync($"Queue.Entry.{Id}"),
            $"{Id} to be installed into its existing folder and leave the queue",
            DownloadTimeout);

        await Assert.That(question).Contains($"• {Manual}").Because("the duplicate check names the manual copy");
        await Assert.That(question).DoesNotContain($"• {Id}").Because("the ID folder is the target, not a duplicate");
        await Assert.That(Directory.EnumerateDirectories(game.ModsFolder, Id + "*")).Count().IsEqualTo(1).Because("the ID folder is adopted, not installed next to");
        await Assert.That(File.ReadAllText(Path.Combine(game.AppDataFolder, "state.json"))).Contains($"\"{Id}\"");
        await Assert.That(Directory.Exists(Path.Combine(game.ModsFolder, Manual))).IsTrue();

        await qmm.SelectRowAsync($"Library.Mod.{Manual}", TimeSpan.FromSeconds(60));
        await qmm.WaitUntilAsync(
            async () => (await qmm.ReadTextAsync("Details.Warning.Text")).Contains($"\"{Id}\"", StringComparison.Ordinal),
            "the library's duplicate warning to name the ID folder");
    }

    // The fake copy holds only its manifest; the real mod brings its assembly and other files.
    private static bool HasModFiles(string folder) =>
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Any(file => Path.GetFileName(file) != "modmanifest.json");
}