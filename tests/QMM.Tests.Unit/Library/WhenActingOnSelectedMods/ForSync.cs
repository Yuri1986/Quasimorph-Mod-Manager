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
}