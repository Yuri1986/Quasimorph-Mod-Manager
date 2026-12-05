using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Settings.WhenChangingTheTheme;

/// <summary>
/// Scenario S18, first part (spec "Settings window" and "Appearance"): the Appearance section's Theme and Accent colour
/// are picked, Save counts the two changes, and <c>settings.json</c> gains exactly those two keys; Cancel after another
/// pick writes nothing. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldSaveOnlyThatSetting
{
    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AndCancelShouldWriteNothing()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.WriteSettings(withSteamCmdStub: true);
        var keysBefore = game.ReadSettings()!.Select(pair => pair.Key).ToList();
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(0);

        await qmm.ClickAsync("TopBar.Settings");
        await qmm.ClickAsync("Settings.Section.Appearance");
        await qmm.SelectRowAsync("Choice.Light");
        await qmm.SelectRowAsync("Choice.Teal");
        await qmm.WaitUntilAsync(async () => await qmm.ReadTextAsync("Settings.Save") == "Save (2)", "Save to count two changes");
        await qmm.ClickAsync("Settings.Save");
        await qmm.WaitGoneAsync("SettingsWindow");

        var settings = game.ReadSettings()!;
        await Assert.That(settings["theme"]?.GetValue<string>()).IsEqualTo("Light");
        await Assert.That(settings["accent"]?.GetValue<string>()).IsEqualTo("Teal");
        await Assert.That(settings.Select(pair => pair.Key).Except(keysBefore)).IsEquivalentTo(["theme", "accent"]);

        var saved = File.ReadAllText(game.SettingsFile);
        await qmm.ClickAsync("TopBar.Settings");
        await qmm.ClickAsync("Settings.Section.Appearance");
        await qmm.SelectRowAsync("Choice.Dark");
        await qmm.ClickAsync("Settings.Cancel");
        await qmm.WaitGoneAsync("SettingsWindow");
        await Assert.That(File.ReadAllText(game.SettingsFile)).IsEqualTo(saved).Because("Cancel writes nothing");
    }
}