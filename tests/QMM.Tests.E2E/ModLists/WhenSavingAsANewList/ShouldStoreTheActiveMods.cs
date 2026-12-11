using System.Text.Json.Nodes;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.ModLists.WhenSavingAsANewList;

/// <summary>
/// Scenario S10, first part (spec "Mod lists"): Mod list ▾ → Save current as new list… stores the Active list in
/// <c>modlists.json</c> under the typed name, makes it current (the top bar shows its name) and saves to the game,
/// leaving the deactivated mod out. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldStoreTheActiveMods
{
    private const string ListName = "E2E Pair";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AndMakeTheListCurrent()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E First", "QMM_E2E_First");
        game.AddMod("E2E Second", "QMM_E2E_Second");
        game.AddMod("E2E Left Out", "QMM_E2E_LeftOut");
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(3);
        await qmm.SelectRowAsync("Library.Mod.E2E Left Out");
        await qmm.ClickAsync("Library.Deactivate");
        await screens.WaitForSaveTextAsync("Apply to game (1)");

        await screens.ClickModListMenuAsync("ModList.SaveAs");
        await qmm.TypeAsync("ModListName.Name", ListName);
        await qmm.ClickAsync("ModListName.Confirm");
        await qmm.WaitGoneAsync("ModListName.Name");

        await qmm.WaitUntilAsync(async () => await qmm.ReadTextAsync("TopBar.ModList.Name") == ListName, "the top bar to show the new list");
        await screens.WaitForSaveTextAsync("Applied");
        await Assert.That(game.ReadModPrefs().Disabled).Contains("QMM_E2E_LeftOut").Because("saving a new list saves to the game");
        var lists = JsonNode.Parse(File.ReadAllText(game.ModListsFile))!.ToJsonString();
        await Assert.That(lists).Contains(ListName);
        await Assert.That(lists).Contains("QMM_E2E_First");
        await Assert.That(lists).Contains("QMM_E2E_Second");
        await Assert.That(lists).DoesNotContain("QMM_E2E_LeftOut").Because("a list keeps only the active mods");
    }
}