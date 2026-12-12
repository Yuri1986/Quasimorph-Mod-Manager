using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Startup.WhenStartingWithoutNetwork;

/// <summary>
/// Scenario S15 (spec "Startup sequence" and "Mod updates", acceptance test 18): with both startup checks on and no
/// network (QMM's proxy is a closed local port), startup shows no dialog, only the status bar's note that the mod
/// update check failed; the top bar's Updates then reports the failure in an error dialog.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldOnlyNoteTheFailedChecks
{
    private const string NotePrefix = "Couldn't check for mod updates";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AndAManualCheckShouldShowTheError()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("3348894966 Double Backpack Size", "QMM_E2E_DoubleBackpack");
        game.WriteSettings(withSteamCmdStub: true);
        game.SetSetting("checkQmmUpdatesOnStartup", true);
        game.SetSetting("checkModUpdatesOnStartup", true);
        var qmm = await machine.StartQmmWithoutNetworkAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(1);

        await qmm.WaitUntilAsync(
            async () => (await qmm.ReadTextsAsync("StatusBar.Note")).Any(note => note.StartsWith(NotePrefix, StringComparison.Ordinal)),
            "the status bar to note that the mod update check failed",
            TimeSpan.FromSeconds(90));
        await Assert.That(await qmm.DialogMessageAsync()).IsNull().Because("an offline start shows no dialog");
        await Assert.That(await qmm.ExistsAsync("ModUpdates.List")).IsFalse();
        await Assert.That(await qmm.ExistsAsync("SelfUpdate.Heading")).IsFalse();

        await qmm.ClickAsync("TopBar.Updates");
        // The error dialog names Steam ("Couldn't reach Steam: ..." or "Steam didn't answer within ..."); "All mods are up
        // to date." doesn't.
        await screens.WaitForDialogAsync("Steam", TimeSpan.FromSeconds(90));
        await screens.AnswerDialogAsync("Close");
    }
}