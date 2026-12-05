using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Setup.WhenTheModsFolderIsMissing;

/// <summary>
/// Scenario S03 (spec "Guard" and "First-run wizard", acceptance test 2): with the game folder's <c>mods</c> folder
/// gone, QMM opens the first-run wizard; after "Skip for now" the main window shows "Setup incomplete" naming the Mods
/// folder, Refresh is refused with a dialog that offers "Open settings", and the Settings window's "Create folder"
/// fixes it: once the window closes the banner goes away (no setting changed, so this needs the re-check on close) and
/// the library scans. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldPointToTheSettings
{
    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task WhereCreateFolderFixesIt()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.WriteSettings(withSteamCmdStub: true);
        Directory.Delete(game.ModsFolder);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await qmm.ClickAsync("Wizard.Skip", TimeSpan.FromSeconds(60));
        await qmm.WaitGoneAsync("FirstRunWizard");

        await qmm.WaitUntilAsync(
            async () => (await qmm.ReadTextAsync("SetupBanner.Text")).Contains("Mods folder", StringComparison.Ordinal),
            "the setup banner to name the Mods folder");
        await qmm.ClickAsync("StatusBar.Refresh");
        var message = await screens.WaitForDialogAsync("Mods folder");
        await screens.AnswerDialogAsync("Open settings");
        await qmm.WaitForAsync("SettingsWindow");

        await qmm.ClickAsync("Setting.ModsFolder.CreateFolder");
        await qmm.WaitUntilAsync(() => Task.FromResult(Directory.Exists(game.ModsFolder)), "Create folder to make the mods folder");
        await qmm.ClickAsync("Settings.Save");
        await qmm.WaitGoneAsync("SettingsWindow");

        await Assert.That(message).Contains("doesn't exist");
        await qmm.WaitUntilAsync(async () => !await qmm.ExistsAsync("SetupBanner.Text") || await qmm.ReadTextAsync("SetupBanner.Text") == string.Empty, "the setup banner to go away");
        await qmm.ClickAsync("StatusBar.Refresh");
        await Assert.That(await qmm.DialogMessageAsync()).IsNull().Because("Refresh passes the guard once the folder exists");
        await screens.WaitForLibraryAsync(0);
    }
}