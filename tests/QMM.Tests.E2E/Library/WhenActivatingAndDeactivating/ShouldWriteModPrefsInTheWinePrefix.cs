using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Library.WhenActivatingAndDeactivating;

/// <summary>
/// Linux confirmation flow 3 (plan 130, spec "Enable, disable and load order"): Deactivate and Save write the mod to
/// <c>modprefs.json</c> as disabled, inside the Wine prefix where the game reads it; Activate and Save enable it
/// again. The Linux twin of <see cref="ShouldWriteModPrefs" />.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldWriteModPrefsInTheWinePrefix
{
    private const string Folder = "E2E Toggle";
    private const string UniqueModName = "QMM_E2E_Toggle";

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("LinuxConfirmation")]
    [RunOn(OS.Linux)]
    public async Task OnLinux()
    {
        using var rig = new LinuxConfirmationRig();
        rig.Game.AddMod("E2E Other", "QMM_E2E_Other");
        rig.Game.AddMod(Folder, UniqueModName);
        rig.WriteSettings(withSteamCmdStub: true);
        await rig.StartAsync();
        await rig.WaitForLibraryAsync(2);

        await rig.Desktop.ClickAsync($"Library.Mod.{Folder}", TimeSpan.FromSeconds(60));
        await rig.Desktop.ClickAsync("Library.Deactivate");
        await rig.Desktop.ClickAsync("StatusBar.Save");
        await AtSpiDesktop.WaitUntilAsync(
            () => Task.FromResult(rig.Game.ReadModPrefs().Disabled.Contains(UniqueModName)),
            $"{UniqueModName} to be in modprefs.json's Disabled list in the Wine prefix");

        await rig.Desktop.ClickAsync($"Library.Mod.{Folder}");
        await rig.Desktop.ClickAsync("Library.Activate");
        await rig.Desktop.ClickAsync("StatusBar.Save");
        await AtSpiDesktop.WaitUntilAsync(
            () => Task.FromResult(!rig.Game.ReadModPrefs().Disabled.Contains(UniqueModName)),
            $"{UniqueModName} to leave modprefs.json's Disabled list");

        await Assert.That(rig.Game.GameDataFolder).IsEqualTo(rig.Heroic.GameDataFolder);
        await Assert.That(rig.Game.ReadModPrefs().Order).IsEquivalentTo(["QMM_E2E_Other", UniqueModName]);
    }
}