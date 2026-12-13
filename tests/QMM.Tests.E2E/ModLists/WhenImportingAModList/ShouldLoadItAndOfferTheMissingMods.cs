using System.Text.Json.Nodes;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.ModLists.WhenImportingAModList;

/// <summary>
/// Scenario S10, second part (spec "Mod lists"): Mod list ▾ → Import from file… reads a shared <c>qmm-mod-list</c>
/// file picked in the system's file dialog, names the mod that isn't installed and offers to queue it ("Not now" here,
/// so nothing downloads), and applies exactly the list's installed mods in its order to the game at once (issue #174),
/// deactivating the rest. The file itself is left alone. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldLoadItAndOfferTheMissingMods
{
    private const string ListName = "E2E Shared";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AndApplyItToTheGame()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E First", "QMM_E2E_First");
        game.AddMod("E2E Second", "QMM_E2E_Second");
        game.AddMod("E2E Third", "QMM_E2E_Third");
        game.WriteSettings(withSteamCmdStub: true);
        var file = WriteListFile(game.Root);
        var original = File.ReadAllText(file);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(3);

        await screens.ClickModListMenuAsync("ModList.Import");
        await qmm.ChooseFileAsync(file);

        // A clean install: the three active mods aren't in the empty "Default" yet, so QMM asks to save them there first.
        await screens.WaitForDialogAsync("aren't stored in");
        await screens.AnswerDialogAsync("Save and switch");
        var message = await screens.WaitForDialogAsync("isn't installed");
        await screens.AnswerDialogAsync("Not now");

        await Assert.That(message).Contains("E2E Missing Mod");
        await screens.WaitForLibraryAsync(2);
        await qmm.WaitUntilAsync(async () => await qmm.ReadTextAsync("TopBar.ModList.Name") == ListName, "the imported list to become current");
        await screens.WaitForSaveTextAsync("Applied");
        var prefs = game.ReadModPrefs();
        await Assert.That(string.Join(", ", prefs.Order.Take(2))).IsEqualTo("QMM_E2E_Third, QMM_E2E_First");
        await Assert.That(prefs.Disabled).IsEquivalentTo(["QMM_E2E_Second"]);
        var lists = File.ReadAllText(game.ModListsFile);
        await Assert.That(lists).Contains(ListName);
        await Assert.That(lists).Contains("QMM_E2E_Second").Because("Save and switch stored the active mods in Default");
        await Assert.That(File.ReadAllText(file)).IsEqualTo(original).Because("importing never changes the file");
    }

    // A list as another QMM exports it: two installed mods in a new order and one Workshop mod that isn't installed.
    private static string WriteListFile(string root)
    {
        var list = new JsonObject
        {
            ["format"] = "qmm-mod-list",
            ["version"] = 1,
            ["name"] = ListName,
            ["mods"] = new JsonArray(
                new JsonObject { ["uniqueModName"] = "QMM_E2E_Third", ["title"] = "E2E Third" },
                new JsonObject { ["uniqueModName"] = "QMM_E2E_First", ["title"] = "E2E First" },
                new JsonObject { ["uniqueModName"] = "QMM_E2E_Missing", ["title"] = "E2E Missing Mod", ["workshopId"] = 3348894966UL }),
        };
        var path = Path.Combine(root, "e2e-shared-list.json");
        File.WriteAllText(path, list.ToJsonString());
        return path;
    }
}