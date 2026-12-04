namespace QMM.Tests.Unit.Library.WhenActingOnSelectedMods;

/// <summary>
/// Spec "Library view", selecting several mods: the selection bar's Sync syncs the selected mods of its list with an
/// unknown baseline together and leaves the other selected mods alone.
/// </summary>
public class ForSync : LibraryViewModelTestBase
{
    private const string BackpackFolder = "3348894966 Double Backpack Size";
    private const string McmFolder = "3469678797 Mod Configuration Menu";

    [Test]
    public async Task OnlyTheSelectedModsWithAnUnknownBaseline_AreSyncedTogether()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.Active.SelectedRows.Add(Row(library, McmFolder));
        library.Active.SelectedRows.Add(Row(library, "MCM"));
        library.Active.SelectedRows.Add(Row(library, BackpackFolder));

        await Assert.That(library.Active.SyncText).IsEqualTo("Sync (2)");
        await library.SyncActiveCommand.ExecuteAsync(null);

        // In list order, not in the order they were selected.
        await Assert.That(Builder.ModUpdateWorkflow.Calls).IsEquivalentTo([$"Sync:{BackpackFolder},{McmFolder}"]);
    }

    [Test]
    public async Task WithNoSelectedModToSync_IsDisabled()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(library.SyncInactiveCommand.CanExecute(null)).IsFalse();
        library.Inactive.SelectedRows.Add(Row(library, "ShowHunger"));

        await Assert.That(library.SyncInactiveCommand.CanExecute(null)).IsFalse();
        await Assert.That(library.Inactive.SyncText).IsEqualTo("Sync (0)");
    }

    [Test]
    public async Task TheSelectionBar_CountsTheSelectedMods()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var changed = new List<string?>();
        library.Active.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        await Assert.That(library.Active.HasMultiSelection).IsFalse();
        library.Active.SelectedRows.Add(Row(library, "MCM"));
        await Assert.That(library.Active.HasMultiSelection).IsFalse();
        library.Active.SelectedRows.Add(Row(library, BackpackFolder));

        await Assert.That(library.Active.HasMultiSelection).IsTrue();
        await Assert.That(library.Active.SelectionText).IsEqualTo("2 mods selected");
        await Assert.That(library.Active.RemoveText).IsEqualTo("Remove (2)...");
        await Assert.That(changed).Contains(nameof(library.Active.SelectionText));
    }

    [Test]
    public async Task SelectingInOneList_ClearsTheOtherAndShowsTheLastSelectedMod()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.Active.SelectedRows.Add(Row(library, "MCM"));
        library.Inactive.SelectedRows.Add(Row(library, "ShowHunger"));

        await Assert.That(library.Active.SelectedRows).IsEmpty();
        await Assert.That(library.SelectedMod?.Folder).IsEqualTo("ShowHunger");
    }

    [Test]
    public async Task AReorder_KeepsTheSelection()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var menu = Row(library, "blvcknwh1te_QM_MCM_IngameMenu");
        library.Active.SelectedRows.Add(menu);
        library.Active.SelectedRows.Add(Row(library, BackpackFolder));

        await menu.MoveUpCommand.ExecuteAsync(null);

        await Assert.That(library.Active.SelectedRows.Select(row => row.Folder))
            .IsEquivalentTo(["blvcknwh1te_QM_MCM_IngameMenu", BackpackFolder]);
    }
}