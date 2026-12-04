namespace QMM.Tests.Unit.Library.WhenActingOnSelectedMods;

/// <summary>
/// Spec "Library view", selecting several mods: the selection bar's Sync syncs the selected mods with an unknown
/// baseline together and leaves the other selected mods alone.
/// </summary>
public class ForSync : LibraryViewModelTestBase
{
    private const string BackpackFolder = "3348894966 Double Backpack Size";
    private const string McmFolder = "3469678797 Mod Configuration Menu";

    [Test]
    public async Task OnlyTheSelectedModsWithAnUnknownBaseline_AreSyncedTogether()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.SelectedMods.Add(Row(library, McmFolder));
        library.SelectedMods.Add(Row(library, "ShowHunger"));
        library.SelectedMods.Add(Row(library, BackpackFolder));

        await Assert.That(library.SyncSelectedText).IsEqualTo("Sync (2)");
        await library.SyncSelectedCommand.ExecuteAsync(null);

        // In list order, not in the order they were selected.
        await Assert.That(Builder.ModUpdateWorkflow.Calls).IsEquivalentTo([$"Sync:{BackpackFolder},{McmFolder}"]);
    }

    [Test]
    public async Task WithNoSelectedModToSync_IsDisabled()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(library.SyncSelectedCommand.CanExecute(null)).IsFalse();
        library.SelectedMods.Add(Row(library, "ShowHunger"));

        await Assert.That(library.SyncSelectedCommand.CanExecute(null)).IsFalse();
        await Assert.That(library.SyncSelectedText).IsEqualTo("Sync (0)");
    }

    [Test]
    public async Task TheSelectionBar_CountsTheSelectedMods()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var changed = new List<string?>();
        library.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        await Assert.That(library.HasSelection).IsFalse();
        library.SelectedMods.Add(Row(library, "ShowHunger"));
        await Assert.That(library.SelectionText).IsEqualTo("1 mod selected");
        library.SelectedMods.Add(Row(library, "MCM"));

        await Assert.That(library.HasSelection).IsTrue();
        await Assert.That(library.SelectionText).IsEqualTo("2 mods selected");
        await Assert.That(library.RemoveSelectedText).IsEqualTo("Remove (2)...");
        await Assert.That(changed).Contains(nameof(library.SelectionText));
    }

    [Test]
    public async Task AReorder_KeepsTheSelection()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var hunger = Row(library, "ShowHunger");
        library.SelectedMods.Add(hunger);
        library.SelectedMods.Add(Row(library, "MCM"));

        await hunger.MoveUpCommand.ExecuteAsync(null);

        await Assert.That(library.SelectedMods.Select(row => row.Folder)).IsEquivalentTo(["ShowHunger", "MCM"]);
    }
}