namespace QMM.Tests.Unit.Library.WhenSearchingModList;

/// <summary>
/// Spec "Library view": the search box of each list filters by title, UniqueModName and source (with the Workshop
/// ID), shows "n of m", and Esc clears it.
/// </summary>
public class ShouldFilterOnEveryKeystroke : LibraryViewModelTestBase
{
    private static string Shown(App.Library.ViewModels.ModListViewModel list) =>
        string.Join(",", list.Rows.Select(row => row.Folder));

    [Test]
    [Arguments("backpack", "3348894966 Double Backpack Size")]
    [Arguments("crynano", "3469678797 Mod Configuration Menu,MCM")]
    [Arguments("3348", "3348894966 Double Backpack Size")]
    [Arguments("manual", "MCM,blvcknwh1te_QM_MCM_IngameMenu")]
    public async Task ByTitleUniqueModNameOrSource(string search, string expected)
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        library.Active.SearchText = search;

        await Assert.That(Shown(library.Active)).IsEqualTo(expected);
        await Assert.That(library.Active.IsFiltered).IsTrue();
    }

    [Test]
    public async Task ShowingHowManyMatch_OrThatNoneDo()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        library.Active.SearchText = "backpack";
        await Assert.That(library.Active.CountText).IsEqualTo("1 of 4");

        library.Active.SearchText = "nothing like this";
        await Assert.That(library.Active.IsEmpty).IsTrue();
        await Assert.That(library.Active.EmptyText).IsEqualTo("No mod matches “nothing like this”.");
    }

    [Test]
    public async Task ClearingTheSearch_ShowsEveryRowAgain_AndKeepsTheSelection()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var backpack = Row(library, "3348894966 Double Backpack Size");
        library.Active.SearchText = "backpack";
        library.Active.Select([backpack]);

        library.Active.ClearSearchCommand.Execute(null);

        await Assert.That(library.Active.SearchText).IsEmpty();
        await Assert.That(library.Active.Rows.Count).IsEqualTo(4);
        await Assert.That(library.Active.SelectedRows).IsEquivalentTo([backpack]);
    }

    [Test]
    public async Task ARowTheSearchHides_IsDeselected()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.Active.Select([Row(library, "MCM")]);

        library.Active.SearchText = "backpack";

        await Assert.That(library.Active.SelectedRows).IsEmpty();
    }

    [Test]
    public async Task ASearch_KeepsFilteringAfterAStagedChange()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.Active.SearchText = "show";

        await Row(library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);

        await Assert.That(Shown(library.Active)).IsEqualTo("ShowHunger");
    }
}