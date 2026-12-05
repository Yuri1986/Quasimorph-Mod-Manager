using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Setup.WhenRunningFirstRunWizard;

/// <summary>
/// Flow 1 (spec "First-run wizard"): a fresh app data folder opens the wizard; stepping through it and typing the game
/// folder, the game data folder and a SteamCMD folder enables Finish on the Ready step, Finish writes them to <c>settings.json</c>, and Refresh then lists the
/// fake game's mod. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldSaveTheTypedFolders
{
    [Test]
    [Explicit]
    [Category("E2E")]
    [RunOn(OS.Windows)]
    public async Task AndTheLibraryUsesThem()
    {
        using var game = new FakeGameInstall();
        game.AddMod("E2E Sample", "QMM_E2E_Sample");
        game.WriteStartupChecksOff();
        using var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), game.AppDataFolder);

        // No folder is set yet, so the wizard opens over the main window; the runner has no Quasimorph to detect.
        // Welcome → Find your game → Get SteamCMD → Pick a look → Ready.
        await qmm.FindAsync("FirstRunWizard");
        await qmm.ClickAsync("Wizard.Next");
        await qmm.TypeAsync("Setting.GameFolder.Text", game.GameFolder);
        await qmm.TypeAsync("Setting.GameDataFolder.Text", game.GameDataFolder);
        await qmm.ClickAsync("Wizard.Next");
        await qmm.TypeAsync("Setting.SteamCmdFolder.Text", game.SteamCmdStubFolder);
        await qmm.ClickAsync("Wizard.Next");
        await qmm.ClickAsync("Wizard.Next");
        var finish = await qmm.FindAsync("Wizard.Finish");
        await qmm.WaitUntilAsync(() => finish.Enabled, "Finish to be enabled by the typed folders");
        qmm.Click(finish);

        await qmm.WaitUntilAsync(() => qmm.TryFind("FirstRunWizard") is null, "the wizard to close");
        var saved = game.ReadSettings();
        await Assert.That(saved).IsNotNull().Because("Finish should write settings.json");
        await Assert.That(saved!["gameFolder"]?.GetValue<string>()).IsEqualTo(game.GameFolder);
        await Assert.That(saved["gameDataFolder"]?.GetValue<string>()).IsEqualTo(game.GameDataFolder);
        await Assert.That(saved["steamCmdFolder"]?.GetValue<string>()).IsEqualTo(game.SteamCmdStubFolder);

        await qmm.ClickAsync("StatusBar.Refresh");
        await qmm.FindAsync("Library.Mod.E2E Sample");
        await Assert.That(qmm.TryFind("SetupBanner.Text")).IsNull().Because("every required setting is valid now");
    }
}