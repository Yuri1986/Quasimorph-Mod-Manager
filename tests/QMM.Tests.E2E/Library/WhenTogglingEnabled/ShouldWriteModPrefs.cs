using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Library.WhenTogglingEnabled;

/// <summary>
/// Flow 3 (spec "Enable, disable and load order", acceptance test 8): the library row's check box disables the mod in
/// the game's <c>modprefs.json</c> and a second click enables it again. No network.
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
    public async Task DisablingThenEnablingTheMod()
    {
        using var game = new FakeGameInstall();
        game.AddMod("E2E Other", "QMM_E2E_Other");
        game.AddMod(Folder, UniqueModName);
        game.WriteSettings(withSteamCmdStub: true);
        using var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), game.AppDataFolder);

        await qmm.ClickAsync($"Library.Mod.Enabled.{Folder}");
        await qmm.WaitUntilAsync(
            () => game.ReadModPrefs().Disabled.Contains(UniqueModName),
            $"{UniqueModName} to be in modprefs.json's Disabled list");

        await qmm.ClickAsync($"Library.Mod.Enabled.{Folder}");
        await qmm.WaitUntilAsync(
            () => !game.ReadModPrefs().Disabled.Contains(UniqueModName),
            $"{UniqueModName} to leave modprefs.json's Disabled list");

        var prefs = game.ReadModPrefs();
        await Assert.That(prefs.Order).IsEquivalentTo(["QMM_E2E_Other", UniqueModName]);
        await Assert.That(prefs.Disabled).IsEmpty();
    }
}