using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Library.WhenRemovingSeveralMods;

/// <summary>
/// Scenario S11, second part (spec "Selecting several mods" and "Remove"): Ctrl+click selects two rows, the selection
/// bar's Remove (n)... asks once, listing both and saying that QMM can't download these manual mods again, and both
/// folders go to the trash while the third mod stays. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldConfirmThemTogether
{
    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AndRemoveEverySelectedMod()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E Keep", "QMM_E2E_Keep");
        var first = game.AddMod("E2E Remove One", "QMM_E2E_RemoveOne");
        var second = game.AddMod("E2E Remove Two", "QMM_E2E_RemoveTwo");
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(3);

        await qmm.SelectRowAsync("Library.Mod.E2E Remove One");
        await qmm.AddRowToSelectionAsync("Library.Mod.E2E Remove Two");
        await qmm.WaitUntilAsync(
            async () => (await qmm.ReadTextAsync("Library.Active.Selection.Text")).Contains('2', StringComparison.Ordinal),
            "the selection bar to count 2 mods");
        await qmm.ClickAsync("Library.Active.Selection.Remove");
        var question = await screens.WaitForDialogAsync("Remove these 2 mods?");
        await screens.AnswerDialogAsync("Remove");

        await Assert.That(question).Contains("E2E Remove One");
        await Assert.That(question).Contains("E2E Remove Two");
        await Assert.That(question).Contains("can't download them again");
        await qmm.WaitUntilAsync(() => Task.FromResult(!Directory.Exists(first) && !Directory.Exists(second)), "both folders to be removed");
        await qmm.WaitUntilAsync(
            () => Task.FromResult(string.Join(", ", game.ReadModPrefs().Order) == "QMM_E2E_Keep"),
            "modprefs.json's Order to keep only the third mod");
        await Assert.That(machine.TrashHolds(first)).IsTrue();
        await Assert.That(machine.TrashHolds(second)).IsTrue();
        await screens.WaitForLibraryAsync(1);
    }
}