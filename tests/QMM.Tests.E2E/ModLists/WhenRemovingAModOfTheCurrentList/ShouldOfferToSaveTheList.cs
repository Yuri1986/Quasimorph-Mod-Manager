using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.ModLists.WhenRemovingAModOfTheCurrentList;

/// <summary>
/// Issue #132 (spec "Mod lists"): after the current list is saved, removing one of its mods lights Save although the
/// load order has no staged edits; Save then writes the list without the removed mod. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldOfferToSaveTheList
{
    private const string Folder = "E2E Drop Me";
    private const string UniqueModName = "QMM_E2E_DropMe";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AndSaveItWithoutTheRemovedMod()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E Stay", "QMM_E2E_Stay");
        game.AddMod(Folder, UniqueModName);
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(2);

        // The first Save fills the empty list "Default" that QMM created at the start; the second brings both mods into it.
        await qmm.SelectRowAsync("Library.Mod.E2E Stay");
        await qmm.ClickAsync("Library.Deactivate");
        await screens.SaveAsync();
        await qmm.SelectRowAsync("Library.Mod.E2E Stay");
        await qmm.ClickAsync("Library.Activate");
        await screens.SaveAsync();
        await qmm.WaitUntilAsync(
            () => Task.FromResult(File.Exists(game.ModListsFile) && File.ReadAllText(game.ModListsFile).Contains(UniqueModName, StringComparison.Ordinal)),
            "the current list to hold both mods");

        await screens.RemoveAsync(Folder);
        await qmm.WaitGoneAsync($"Library.Mod.{Folder}");

        await screens.WaitForSaveTextAsync("Apply to game (1)");
        await screens.SaveAsync();
        await qmm.WaitUntilAsync(
            () => Task.FromResult(!File.ReadAllText(game.ModListsFile).Contains(UniqueModName, StringComparison.Ordinal)),
            "the current list to drop the removed mod");
        await Assert.That(File.ReadAllText(game.ModListsFile)).Contains("QMM_E2E_Stay");
    }
}