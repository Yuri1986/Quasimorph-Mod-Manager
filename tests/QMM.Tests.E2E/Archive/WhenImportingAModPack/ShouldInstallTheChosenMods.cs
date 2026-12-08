using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Archive.WhenImportingAModPack;

/// <summary>
/// Scenario S13, second part (spec "From archive", acceptance test 22): a zip that holds two mods, one of them nested
/// deeper, opens the mod picker with both selected, and Install puts each into its own folder named after its
/// UniqueModName, both appended to the load order. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldInstallTheChosenMods
{
    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task FromTheModPicker()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.WriteSettings(withSteamCmdStub: true);
        game.SetSetting("trustNoticeAcknowledged", true);
        var archive = new ArchiveBuilder(game.Root).ModZip(
            "e2e-pack.zip",
            ("Pack/Alpha", "QMM_E2E_PackAlpha"),
            ("Pack/extras/Beta", "QMM_E2E_PackBeta"));
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(0);

        await screens.ImportArchiveAsync(archive);
        await qmm.WaitForAsync("ModRootPicker.List");
        await qmm.WaitUntilAsync(() => qmm.IsEnabledAsync("ModRootPicker.Install"), "Install to be enabled with both mods selected");
        await qmm.ClickAsync("ModRootPicker.Install");

        foreach (var name in new[] { "QMM_E2E_PackAlpha", "QMM_E2E_PackBeta" })
        {
            await qmm.WaitUntilAsync(
                () => Task.FromResult(File.Exists(Path.Combine(game.ModsFolder, name, "modmanifest.json"))),
                $"{name} to be installed in its own folder");
        }

        await qmm.WaitUntilAsync(
            () => Task.FromResult(game.ReadModPrefs().Order.Count == 2 && game.ReadModPrefs().Disabled.Count == 2),
            "both mods to be appended to Order, disabled");
        await screens.WaitForInactiveAsync(2);
        await screens.WaitForLibraryAsync(0);
    }
}