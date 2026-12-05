using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Setup.WhenRunningFirstRunWizard;

/// <summary>
/// Scenario S02, first part (spec "First-run wizard"): a fresh app data folder opens the wizard; typing the game
/// folder, the game data folder and a SteamCMD folder enables Finish, Finish writes them to <c>settings.json</c>, and
/// the library then lists the fake game's mod with no setup banner. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldSaveTheTypedFolders
{
    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AndTheLibraryUsesThem()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E Sample", "QMM_E2E_Sample");
        game.WriteStartupChecksOff();
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);

        // Welcome → Find your game: type over whatever detection proposed.
        await qmm.WaitForAsync("FirstRunWizard", TimeSpan.FromSeconds(60));
        await qmm.ClickAsync("Wizard.Next");
        await qmm.TypeAsync("Setting.GameFolder.Text", game.GameFolder);
        await qmm.TypeAsync("Setting.GameDataFolder.Text", game.GameDataFolder);
        await screens.FinishWizardFromGameStepAsync(game.SteamCmdStubFolder);

        var saved = game.ReadSettings();
        await Assert.That(saved).IsNotNull().Because("Finish should write settings.json");
        await Assert.That(saved!["gameFolder"]?.GetValue<string>()).IsEqualTo(game.GameFolder);
        await Assert.That(saved["gameDataFolder"]?.GetValue<string>()).IsEqualTo(game.GameDataFolder);
        await Assert.That(saved["steamCmdFolder"]?.GetValue<string>()).IsEqualTo(game.SteamCmdStubFolder);

        await qmm.ClickAsync("StatusBar.Refresh");
        await qmm.WaitForAsync("Library.Mod.E2E Sample");
        await Assert.That(await qmm.ExistsAsync("SetupBanner.Text")).IsFalse().Because("every required setting is valid now");
    }
}