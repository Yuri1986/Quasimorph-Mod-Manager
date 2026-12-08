using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Setup.WhenStartingWithADetectableInstall;

/// <summary>
/// Scenario S01 (spec "Auto-detection" and "First-run wizard", acceptance tests 1 and 15): a fake install that this
/// system's detection can find (GOG's registry key and <c>LocalLow</c> on Windows; Heroic from a package, from Flathub
/// and with a Proton-style prefix on Linux, against a <c>wineboot</c> prefix), holding a Workshop-named mod and a
/// manual <c>MCM</c>. The wizard fills in the game folder and the game data folder by itself; after Finish the library
/// offers to sync the Workshop mod, whose baseline is unknown (issue #136), and after "No, I'll choose" the library
/// lists both mods, the Workshop one with its ID and <c>MCM</c> as Manual. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldProposeItsFolders
{
    private const string WorkshopFolder = "3348894966 Double Backpack Size";
    private const string ManualFolder = "MCM";

    // The installs this system's detection knows (a data source, so static as TUnit requires).
    public static IEnumerable<DetectableInstall> Installs() => OperatingSystem.IsWindows()
        ? [DetectableInstall.GogRegistry]
        : [DetectableInstall.HeroicNative, DetectableInstall.HeroicFlatpak, DetectableInstall.HeroicProton];

    [Test]
    [Explicit]
    [Category("E2E")]
    [MethodDataSource(nameof(Installs))]
    public async Task AndTheLibraryListsTheExistingMods(DetectableInstall install)
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create(install);
        machine.Game.AddMod(WorkshopFolder, "QMM_E2E_DoubleBackpack");
        machine.Game.AddMod(ManualFolder, "Crynano_ModConfigMenu");
        machine.Game.WriteStartupChecksOff();
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);

        // No folder is set, so the wizard opens: Welcome → Find your game.
        await qmm.WaitForAsync("FirstRunWizard", TimeSpan.FromSeconds(60));
        await qmm.ClickAsync("Wizard.Next");
        string gameFolder = string.Empty, gameDataFolder = string.Empty;
        await qmm.WaitUntilAsync(
            async () => (gameFolder = await qmm.ReadTextAsync("Setting.GameFolder.Text")) == machine.Game.GameFolder
                && (gameDataFolder = await qmm.ReadTextAsync("Setting.GameDataFolder.Text")) == machine.DetectedGameDataFolder,
            $"the detected folders (game folder '{gameFolder}', game data folder '{gameDataFolder}')");

        await screens.FinishWizardFromGameStepAsync(machine.Game.SteamCmdStubFolder);
        var offer = await screens.WaitForDialogAsync("QMM found 1 Workshop mods", TimeSpan.FromSeconds(60));
        await Assert.That(offer).Contains("Sync them all now?");
        await screens.AnswerDialogAsync("No, I'll choose");
        await screens.WaitForLibraryAsync(2);
        await qmm.SelectRowAsync($"Library.Mod.{WorkshopFolder}");
        await qmm.WaitUntilAsync(
            async () => await qmm.ReadTextAsync("Details.Source") == "Workshop 3348894966",
            "the Workshop mod to show its ID as its source");
        await qmm.SelectRowAsync($"Library.Mod.{ManualFolder}");
        await qmm.WaitUntilAsync(async () => await qmm.ReadTextAsync("Details.Source") == "Manual", "MCM to show as Manual");

        var saved = machine.Game.ReadSettings();
        await Assert.That(saved?["gameFolder"]?.GetValue<string>()).IsEqualTo(machine.Game.GameFolder);
        await Assert.That(saved?["gameDataFolder"]?.GetValue<string>()).IsEqualTo(machine.DetectedGameDataFolder);
    }
}