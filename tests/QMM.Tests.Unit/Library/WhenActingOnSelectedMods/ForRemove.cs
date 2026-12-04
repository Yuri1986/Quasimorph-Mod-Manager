namespace QMM.Tests.Unit.Library.WhenActingOnSelectedMods;

/// <summary>
/// Spec "Remove": the selection bar's Remove (and Delete) hands every selected mod to the removal workflow at once,
/// then scans again.
/// </summary>
public class ForRemove : LibraryViewModelTestBase
{
    [Test]
    public async Task EverySelectedMod_IsRemovedTogether_ThenTheLibraryIsScannedAgain()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.SelectedMods.Add(Row(library, "ShowHunger"));
        library.SelectedMods.Add(Row(library, "MCM"));

        await library.RemoveSelectedCommand.ExecuteAsync(null);

        await Assert.That(Builder.Removal.BatchRequests.Single().Select(mod => mod.Folder))
            .IsEquivalentTo(["MCM", "ShowHunger"]);
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(2);
        await Assert.That(library.SelectedMods).IsEmpty();
    }

    [Test]
    public async Task NothingRemoved_DoesntScanAgain()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        Builder.Removal.Result = false;
        library.SelectedMods.Add(Row(library, "ShowHunger"));

        await library.RemoveSelectedCommand.ExecuteAsync(null);

        await Assert.That(Builder.Removal.BatchRequests).Count().IsEqualTo(1);
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(1);
    }

    [Test]
    public async Task WithoutASelection_IsDisabled()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(library.RemoveSelectedCommand.CanExecute(null)).IsFalse();
    }
}