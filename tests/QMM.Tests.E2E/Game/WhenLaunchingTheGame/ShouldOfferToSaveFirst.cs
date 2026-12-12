using System.Text.Json.Nodes;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Game.WhenLaunchingTheGame;

/// <summary>
/// Scenario S17 (spec "Status bar" and "Launch command"): with a staged deactivation, Launch game asks to save first;
/// "Apply and launch" writes <c>modprefs.json</c> and starts the Launch command, here the fake game (directly on
/// Windows, under Wine on Linux), which QMM's guard then sees as running. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldOfferToSaveFirst
{
    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task ThenStartTheLaunchCommand()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E Keep", "QMM_E2E_Keep");
        game.AddMod("E2E Switch Off", "QMM_E2E_SwitchOff");
        game.WriteSettings(withSteamCmdStub: true);
        var launchCommand = machine.PrepareGameLaunchCommand();
        game.SetSetting("launchCommand", launchCommand);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(2);
        await qmm.SelectRowAsync("Library.Mod.E2E Switch Off");
        await qmm.ClickAsync("Library.Deactivate");
        await screens.WaitForSaveTextAsync("Apply to game (1)");

        await qmm.ClickAsync("StatusBar.LaunchGame");
        await screens.WaitForDialogAsync("that the game won't see unless you apply them");
        await screens.AnswerDialogAsync("Apply and launch");

        await machine.WaitForGameAsync(TimeSpan.FromMinutes(2));
        await screens.WaitForSaveTextAsync("Applied");
        await Assert.That(game.ReadModPrefs().Disabled).IsEquivalentTo(["QMM_E2E_SwitchOff"]);

        await qmm.SelectRowAsync("Library.Mod.E2E Keep");
        await qmm.ClickAsync("Library.Deactivate");
        await qmm.ClickAsync("StatusBar.Save");
        await screens.WaitForDialogAsync("Quasimorph is running");
        await screens.AnswerDialogAsync("Close");
        await Assert.That(game.ReadSettings()?["launchCommand"]?.GetValue<string>()).IsEqualTo(launchCommand);
    }
}