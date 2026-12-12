namespace QMM.Tests.Unit.Library.WhenSelectingRows;

/// <summary>
/// Spec "Library view", selecting several mods: the bar above each list counts the selected mods.
/// </summary>
public class ForSelectionBar : LibraryViewModelTestBase
{
    private const string BackpackFolder = "3348894966 Double Backpack Size";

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
}