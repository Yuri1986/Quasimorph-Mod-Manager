using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Guard.WhenTheGameRuns;

/// <summary>
/// Scenario S12, second part (spec "Rules" 5 and "Guard"): while the fake game runs, every other change that needs the
/// game closed is refused with "Quasimorph is running" and changes nothing: Save of a staged deactivation
/// (enable/disable), Save of an Auto-sort (reorder), Clean up mod list and Add mod → From archive (install). Remove is
/// the first part; Update and the download queue need the network (PR 3). No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldRefuseEveryChange
{
    private const string Running = "Quasimorph is running";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task ThatNeedsTheGameClosed()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E Ingame Menu", "QMM_E2E_IngameMenu", "QMM_E2E_ModConfigMenu");
        game.AddMod("E2E MCM", "QMM_E2E_ModConfigMenu");
        game.WriteSettings(withSteamCmdStub: true);
        game.SetSetting("trustNoticeAcknowledged", true);
        var archive = new ArchiveBuilder(game.Root).ModZip("archived.zip", ("E2E Archived", "QMM_E2E_Archived"));
        var prefsBefore = File.ReadAllText(Path.Combine(game.GameDataFolder, "modprefs.json"));
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(2);
        await machine.StartGameAsync();

        await qmm.SelectRowAsync("Library.Mod.E2E MCM");
        await qmm.ClickAsync("Library.Deactivate");
        await screens.WaitForSaveTextAsync("Apply to game (1)");
        await qmm.ClickAsync("StatusBar.Save");
        await screens.WaitForDialogAsync(Running);
        await screens.AnswerDialogAsync("Close");
        await screens.WaitForSaveTextAsync("Apply to game (1)");
        await qmm.ClickAsync("StatusBar.Restore");
        await screens.WaitForSaveTextAsync("Applied");

        await qmm.ClickAsync("Library.AutoSort");
        await screens.WaitForSaveTextAsync("Apply to game (1)");
        await qmm.ClickAsync("StatusBar.Save");
        await screens.WaitForDialogAsync(Running);
        await screens.AnswerDialogAsync("Close");
        await qmm.ClickAsync("StatusBar.Restore");
        await screens.WaitForSaveTextAsync("Applied");

        await screens.ClickMoreAsync("More.CleanUpModList");
        await screens.WaitForDialogAsync(Running);
        await screens.AnswerDialogAsync("Close");

        await screens.ImportArchiveAsync(archive);
        await screens.WaitForDialogAsync(Running);
        await screens.AnswerDialogAsync("Close");

        await Assert.That(File.ReadAllText(Path.Combine(game.GameDataFolder, "modprefs.json"))).IsEqualTo(prefsBefore);
        await Assert.That(game.ModPrefsBackups()).IsEmpty();
        await Assert.That(Directory.Exists(Path.Combine(game.ModsFolder, "QMM_E2E_Archived"))).IsFalse();
    }
}