namespace QMM.Tests.Unit.Library.WhenSelectingRows;

/// <summary>
/// A selection lives in one list at a time and survives a reorder.
/// </summary>
public class ForBothLists : LibraryViewModelTestBase
{
    private const string BackpackFolder = "3348894966 Double Backpack Size";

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

        menu.MoveUpCommand.Execute(null);

        await Assert.That(library.Active.SelectedRows.Select(row => row.Folder))
            .IsEquivalentTo(["blvcknwh1te_QM_MCM_IngameMenu", BackpackFolder]);
    }
}