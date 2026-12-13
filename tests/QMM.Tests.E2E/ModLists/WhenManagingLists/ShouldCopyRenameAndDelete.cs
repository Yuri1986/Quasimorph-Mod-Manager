using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Abstractions;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.ModLists.WhenManagingLists;

/// <summary>
/// Scenario S10, list management (spec "Mod lists", issue 141): Mod list ▾ → Copy current list adds "&lt;name&gt;_Copy"
/// and makes it current, Rename current list… renames it, and Delete current list… removes it after the confirmation
/// and falls back to "Default", the empty list a clean install starts with. Each step shows in the top bar and in
/// <c>modlists.json</c>. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldCopyRenameAndDelete
{
    private const string ListName = "E2E Pair";
    private const string CopyName = ListName + "_Copy";
    private const string RenamedName = "E2E Renamed";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task TheCurrentList()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E First", "QMM_E2E_First");
        game.AddMod("E2E Second", "QMM_E2E_Second");
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(2);
        await WaitForCurrentAsync(qmm, "Default");
        await qmm.WaitUntilAsync(
            () => Task.FromResult(File.Exists(game.ModListsFile) && File.ReadAllText(game.ModListsFile).Contains("\"Default\"", StringComparison.Ordinal)),
            "the clean install to save the empty list Default");
        await screens.ClickModListMenuAsync("ModList.SaveAs");
        await qmm.TypeAsync("ModListName.Name", ListName);
        await qmm.ClickAsync("ModListName.Confirm");
        await WaitForCurrentAsync(qmm, ListName);

        await screens.ClickModListMenuAsync("ModList.Copy");
        await WaitForCurrentAsync(qmm, CopyName);

        await screens.ClickModListMenuAsync("ModList.Rename");
        await qmm.TypeAsync("ModListName.Name", RenamedName);
        await qmm.ClickAsync("ModListName.Confirm");
        await qmm.WaitGoneAsync("ModListName.Name");
        await WaitForCurrentAsync(qmm, RenamedName);
        await WaitForFileAsync(qmm, game.ModListsFile, text => !text.Contains(CopyName, StringComparison.Ordinal), "modlists.json to hold the renamed list");
        var renamed = File.ReadAllText(game.ModListsFile);
        await Assert.That(renamed).Contains(RenamedName);
        await Assert.That(renamed).DoesNotContain(CopyName);

        await screens.ClickModListMenuAsync("ModList.Delete");
        await qmm.WaitUntilAsync(async () => await qmm.ReadTextAsync("Dialog.Button1") == "Delete", "the delete confirmation");
        await qmm.ClickAsync("Dialog.Button1");
        await WaitForCurrentAsync(qmm, "Default");
        await WaitForFileAsync(qmm, game.ModListsFile, text => !text.Contains(RenamedName, StringComparison.Ordinal), "modlists.json to drop the deleted list");
        var lists = File.ReadAllText(game.ModListsFile);
        await Assert.That(lists).DoesNotContain(RenamedName).Because("the deleted list is gone");
        await Assert.That(lists).Contains(ListName).Because("deleting the copy leaves the original");
    }

    private static Task WaitForCurrentAsync(IQmmDriver qmm, string name) =>
        qmm.WaitUntilAsync(async () => await qmm.ReadTextAsync("TopBar.ModList.Name") == name, $"the top bar to show {name}");

    // QMM shows a list change in the top bar before it writes modlists.json (the write replaces the file in one move),
    // so the file is read once it has caught up, not as soon as the top bar changes.
    private static Task WaitForFileAsync(IQmmDriver qmm, string path, Func<string, bool> condition, string description) =>
        qmm.WaitUntilAsync(() => Task.FromResult(condition(File.ReadAllText(path))), description);
}