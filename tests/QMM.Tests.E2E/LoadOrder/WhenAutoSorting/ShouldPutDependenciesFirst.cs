using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.LoadOrder.WhenAutoSorting;

/// <summary>
/// Scenario S09, second part (spec "Auto-sort", acceptance test 9): the observed case, an in-game menu mod listed before
/// the Mod Configuration Menu it depends on, is sorted so the menu loads first, staged until Save; a dependency cycle
/// is reported as a path and changes nothing. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldPutDependenciesFirst
{
    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AndSaveTheSortedOrder()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E Ingame Menu", "QMM_E2E_IngameMenu", "QMM_E2E_ModConfigMenu");
        game.AddMod("E2E MCM", "QMM_E2E_ModConfigMenu");
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(2);

        await qmm.ClickAsync("Library.AutoSort");
        await screens.WaitForSaveTextAsync("Apply to game (1)");
        await screens.SaveAsync();

        await Assert.That(string.Join(", ", game.ReadModPrefs().Order)).IsEqualTo("QMM_E2E_ModConfigMenu, QMM_E2E_IngameMenu");
    }

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task ButReportACycleAndChangeNothing()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E Chicken", "QMM_E2E_Chicken", "QMM_E2E_Egg");
        game.AddMod("E2E Egg", "QMM_E2E_Egg", "QMM_E2E_Chicken");
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(2);

        await qmm.ClickAsync("Library.AutoSort");
        var message = await screens.WaitForDialogAsync("Nothing was changed");
        await screens.AnswerDialogAsync("Close");

        await Assert.That(message).Contains("QMM_E2E_Chicken → QMM_E2E_Egg → QMM_E2E_Chicken")
            .Or.Contains("QMM_E2E_Egg → QMM_E2E_Chicken → QMM_E2E_Egg");
        await screens.WaitForSaveTextAsync("Applied");
        await Assert.That(string.Join(", ", game.ReadModPrefs().Order)).IsEqualTo("QMM_E2E_Chicken, QMM_E2E_Egg");
    }
}