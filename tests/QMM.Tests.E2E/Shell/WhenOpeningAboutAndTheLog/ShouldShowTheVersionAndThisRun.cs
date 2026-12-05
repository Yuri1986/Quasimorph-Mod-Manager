using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Shell.WhenOpeningAboutAndTheLog;

/// <summary>
/// Scenario S18, second part (spec "Log pane" and "Application commands"): More → About QMM shows a version and the
/// MIT licence, and the status bar's Log opens the drawer with this run's entries (the startup scan at least). No
/// network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldShowTheVersionAndThisRun
{
    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task InAboutAndTheLogDrawer()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E Keep", "QMM_E2E_Keep");
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(1);

        await screens.ClickMoreAsync("More.About");
        await qmm.WaitUntilAsync(async () => (await qmm.ReadTextAsync("About.Version")).Any(char.IsDigit), "About to show a version");
        await Assert.That(await qmm.ReadTextAsync("About.License")).Contains("MIT");
        await qmm.ClickAsync("About.Close");
        await qmm.WaitGoneAsync("About");

        await qmm.ClickAsync("StatusBar.Log");
        await qmm.WaitForAsync("LogPane.Entries");
        await qmm.ClickAsync("LogPane.Close");
        await qmm.WaitGoneAsync("LogPane.Entries");
    }
}