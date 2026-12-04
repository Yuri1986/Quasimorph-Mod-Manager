using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Library.WhenActivatingAndDeactivating;

/// <summary>
/// Flow 3 (spec "Enable, disable and load order", acceptance test 8): « moves the selected mod to the Inactive list
/// and Save writes it to the game's <c>modprefs.json</c> as disabled; » and Save enable it again. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldWriteModPrefs
{
    private const string Folder = "E2E Toggle";
    private const string UniqueModName = "QMM_E2E_Toggle";

    [Test]
    [Explicit]
    [Category("E2E")]
    [RunOn(OS.Windows)]
    public async Task DeactivatingThenActivatingTheMod_AndSaving()
    {
        using var game = new FakeGameInstall();
        game.AddMod("E2E Other", "QMM_E2E_Other");
        game.AddMod(Folder, UniqueModName);
        game.WriteSettings(withSteamCmdStub: true);
        using var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), game.AppDataFolder);

        await qmm.ClickAsync($"Library.Mod.{Folder}");
        await qmm.ClickAsync("Library.Deactivate");
        await Assert.That(game.ReadModPrefs().Disabled).DoesNotContain(UniqueModName).Because("nothing is written before Save");
        await qmm.ClickAsync("StatusBar.Save");
        await qmm.WaitUntilAsync(
            () => game.ReadModPrefs().Disabled.Contains(UniqueModName),
            $"{UniqueModName} to be in modprefs.json's Disabled list");

        await qmm.ClickAsync($"Library.Mod.{Folder}");
        await qmm.ClickAsync("Library.Activate");
        await qmm.ClickAsync("StatusBar.Save");
        await qmm.WaitUntilAsync(
            () => !game.ReadModPrefs().Disabled.Contains(UniqueModName),
            $"{UniqueModName} to leave modprefs.json's Disabled list");

        var prefs = game.ReadModPrefs();
        await Assert.That(prefs.Order).IsEquivalentTo(["QMM_E2E_Other", UniqueModName]);
        await Assert.That(prefs.Disabled).IsEmpty();
    }
}