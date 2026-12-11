using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.LoadOrder.WhenReorderingTheLoadOrder;

/// <summary>
/// Scenario S09, first part (spec "Enable, disable and load order", acceptance test 8): ↑ moves the selected active mod
/// up, the edit is staged ("Save (1)") and nothing is written until Save, which writes <c>modprefs.json</c>'s
/// <c>Order</c> after a timestamped backup; a second edit is dropped by Restore without a write. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldWriteOnlyOnSave
{
    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AndRestoreShouldDropTheStagedEdit()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E First", "QMM_E2E_First");
        game.AddMod("E2E Second", "QMM_E2E_Second");
        game.AddMod("E2E Third", "QMM_E2E_Third");
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(3);

        await qmm.SelectRowAsync("Library.Mod.E2E Third");
        await qmm.ClickAsync("Library.MoveUp");
        await screens.WaitForSaveTextAsync("Apply to game (1)");
        await Assert.That(string.Join(", ", game.ReadModPrefs().Order)).IsEqualTo("QMM_E2E_First, QMM_E2E_Second, QMM_E2E_Third")
            .Because("a staged edit writes nothing");

        await screens.SaveAsync();
        await Assert.That(string.Join(", ", game.ReadModPrefs().Order)).IsEqualTo("QMM_E2E_First, QMM_E2E_Third, QMM_E2E_Second");
        await Assert.That(game.ModPrefsBackups()).Count().IsEqualTo(1).Because("Save keeps a backup before it writes");

        await qmm.SelectRowAsync("Library.Mod.E2E Third");
        await qmm.ClickAsync("Library.MoveUp");
        await screens.WaitForSaveTextAsync("Apply to game (1)");
        await qmm.ClickAsync("StatusBar.Restore");
        await screens.WaitForSaveTextAsync("Applied");
        await Assert.That(string.Join(", ", game.ReadModPrefs().Order)).IsEqualTo("QMM_E2E_First, QMM_E2E_Third, QMM_E2E_Second");
        await Assert.That(game.ModPrefsBackups()).Count().IsEqualTo(1).Because("Restore writes nothing");
    }
}