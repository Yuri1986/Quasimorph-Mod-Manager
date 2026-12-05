using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Setup.WhenDetectingAHeroicInstall;

/// <summary>
/// Linux confirmation flow 1 (plan 130, spec "Auto-detection", issue 25): with Heroic's files in a home folder and the
/// game data folder inside a Wine prefix that <c>wineboot</c> made, the first-run wizard fills in the game folder and
/// the game data folder by itself, for Heroic from a package, from Flathub, and with a Proton-style prefix. Runs in
/// the nightly Linux confirmation job only.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ForEachHeroicLayout
{
    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("LinuxConfirmation")]
    [RunOn(OS.Linux)]
    [Arguments(HeroicLayout.Native)]
    [Arguments(HeroicLayout.Flatpak)]
    [Arguments(HeroicLayout.Proton)]
    public async Task TheWizardFindsTheGameAndItsDataFolder(HeroicLayout layout)
    {
        using var rig = new LinuxConfirmationRig(layout);
        if (layout != HeroicLayout.Proton)
        {
            await Assert.That(rig.Heroic.WineLocalLowExisted).IsTrue()
                .Because("wineboot should have made AppData/LocalLow for the current user, where the game keeps its data");
        }

        await rig.StartAsync();

        // No settings.json, so the wizard opens: Welcome → Find your game.
        await rig.Desktop.FindAsync("FirstRunWizard", TimeSpan.FromSeconds(60));
        await rig.Desktop.ClickAsync("Wizard.Next");

        string gameFolder = string.Empty, gameDataFolder = string.Empty;
        await AtSpiDesktop.WaitUntilAsync(
            async () => (gameFolder = await rig.Desktop.ReadTextAsync("Setting.GameFolder.Text")) == rig.Game.GameFolder
                && (gameDataFolder = await rig.Desktop.ReadTextAsync("Setting.GameDataFolder.Text")) == rig.Heroic.GameDataFolder,
            $"the detected folders (game folder '{gameFolder}', game data folder '{gameDataFolder}')");
    }
}