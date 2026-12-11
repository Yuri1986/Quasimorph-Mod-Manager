using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Library.WhenActivatingAndDeactivating;

/// <summary>
/// Scenario S09, first part (spec "Enable, disable and load order", acceptance test 8): « moves the selected mod to
/// the Inactive list and nothing is written until Save, which writes it to the game's <c>modprefs.json</c> as disabled
/// (on Linux inside the Wine prefix, where the game reads it); » and Save enable it again. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldWriteModPrefs
{
    private const string Folder = "E2E Toggle";
    private const string UniqueModName = "QMM_E2E_Toggle";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task DeactivatingThenActivatingTheMod_AndSaving()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E Other", "QMM_E2E_Other");
        game.AddMod(Folder, UniqueModName);
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(2);

        await qmm.SelectRowAsync($"Library.Mod.{Folder}");
        await qmm.ClickAsync("Library.Deactivate");
        await qmm.WaitUntilAsync(async () => await qmm.ReadTextAsync("StatusBar.Save.Text") != "Applied", "Save to count the staged change");
        await Assert.That(game.ReadModPrefs().Disabled).DoesNotContain(UniqueModName).Because("nothing is written before Save");
        await qmm.ClickAsync("StatusBar.Save");
        await qmm.WaitUntilAsync(
            () => Task.FromResult(game.ReadModPrefs().Disabled.Contains(UniqueModName)),
            $"{UniqueModName} to be in modprefs.json's Disabled list");

        await qmm.SelectRowAsync($"Library.Mod.{Folder}");
        await qmm.ClickAsync("Library.Activate");
        await qmm.ClickAsync("StatusBar.Save");
        await qmm.WaitUntilAsync(
            () => Task.FromResult(!game.ReadModPrefs().Disabled.Contains(UniqueModName)),
            $"{UniqueModName} to leave modprefs.json's Disabled list");

        var prefs = game.ReadModPrefs();
        await Assert.That(prefs.Order).IsEquivalentTo(["QMM_E2E_Other", UniqueModName]);
        await Assert.That(prefs.Disabled).IsEmpty();
        await Assert.That(game.GameDataFolder).IsEqualTo(machine.DetectedGameDataFolder);
    }
}