namespace QMM.Tests.Unit.Library.WhenActingOnSelectedMods;

/// <summary>
/// Spec "Remove": the selection bar's Remove (and Delete) hands every selected mod of the list to the removal workflow
/// at once, then scans again.
/// </summary>
public class ForRemove : LibraryViewModelTestBase
{
    [Test]
    public async Task EverySelectedMod_IsRemovedTogether_ThenTheLibraryIsScannedAgain()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.Active.SelectedRows.Add(Row(library, "MCM"));
        library.Active.SelectedRows.Add(Row(library, "blvcknwh1te_QM_MCM_IngameMenu"));

        await library.RemoveActiveCommand.ExecuteAsync(null);

        await Assert.That(Builder.Removal.BatchRequests.Single().Select(mod => mod.Folder))
            .IsEquivalentTo(["MCM", "blvcknwh1te_QM_MCM_IngameMenu"]);
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(2);
    }

    [Test]
    public async Task Delete_RemovesTheSelectedRowsOfTheList()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.Inactive.SelectedRows.Add(Row(library, "ShowHunger"));

        await library.RemoveSelectedCommand.ExecuteAsync(null);

        await Assert.That(Builder.Removal.BatchRequests.Single().Select(mod => mod.Folder)).IsEquivalentTo(["ShowHunger"]);
    }

    [Test]
    public async Task NothingRemoved_DoesntScanAgain()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        Builder.Removal.Result = false;
        library.Inactive.SelectedRows.Add(Row(library, "ShowHunger"));

        await library.RemoveInactiveCommand.ExecuteAsync(null);

        await Assert.That(Builder.Removal.BatchRequests).Count().IsEqualTo(1);
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(1);
    }

    [Test]
    public async Task WithoutASelection_IsDisabled()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(library.RemoveSelectedCommand.CanExecute(null)).IsFalse();
        await Assert.That(library.RemoveActiveCommand.CanExecute(null)).IsFalse();
    }
}