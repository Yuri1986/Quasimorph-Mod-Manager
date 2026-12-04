using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Library.WhenStagingLoadOrder;

/// <summary>
/// Drag and drop and ↑ / ↓ in the Active list reorder the staged load order (spec "Load order").
/// </summary>
public class ForMoves : LibraryViewModelTestBase
{
    // Order: DoubleBackpackSize, Crynano_ModConfigMenu (two folders), blvcknwh1te_QM_MCM_IngameMenu; ShowHunger disabled.
    private const string Backpack = "3348894966 Double Backpack Size";
    private const string Mcm = "3469678797 Mod Configuration Menu";
    private const string IngameMenu = "blvcknwh1te_QM_MCM_IngameMenu";

    private static string ActiveFolders(App.Library.ViewModels.LibraryViewModel library) =>
        string.Join(",", library.Active.Rows.Select(row => row.Folder));

    [Test]
    public async Task TheActiveListFollowsTheLoadOrder()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(ActiveFolders(library)).IsEqualTo($"{Backpack},{Mcm},MCM,{IngameMenu}");
    }

    [Test]
    public async Task DraggingDown_PutsTheModAfterTheTarget()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await library.MoveAsync(Row(library, Backpack), Row(library, IngameMenu));

        await Assert.That(ActiveFolders(library)).IsEqualTo($"{Mcm},MCM,{IngameMenu},{Backpack}");
        await Assert.That(Row(library, Backpack).LoadPosition).IsEqualTo(3);
        await Assert.That(Row(library, "MCM").LoadPosition).IsEqualTo(1);
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(library.ChangeCount).IsEqualTo(1);
    }

    [Test]
    public async Task DraggingUp_PutsTheModBeforeTheTarget()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await library.MoveAsync(Row(library, IngameMenu), Row(library, Mcm));

        await Assert.That(ActiveFolders(library)).IsEqualTo($"{Backpack},{IngameMenu},{Mcm},MCM");
    }

    [Test]
    public async Task MovingADependentBeforeItsDependency_WarnsOnIt()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await library.MoveAsync(Row(library, IngameMenu), Row(library, Backpack));

        await Assert.That(Row(library, IngameMenu).HasWarning).IsTrue();
    }

    [Test]
    public async Task TheSelectionStaysOnTheMovedRow()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var row = Row(library, IngameMenu);
        library.Active.SelectedRows.Add(row);

        await library.MoveUpCommand.ExecuteAsync(null);

        await Assert.That(library.SelectedMod).IsSameReferenceAs(row);
        await Assert.That(library.Active.SelectedRows).Contains(row);
        await Assert.That(ActiveFolders(library)).IsEqualTo($"{Backpack},{IngameMenu},{Mcm},MCM");
    }

    [Test]
    public async Task MoveDown_GoesOnePlaceLater()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Row(library, Backpack).MoveDownCommand.ExecuteAsync(null);

        await Assert.That(ActiveFolders(library)).IsEqualTo($"{Mcm},MCM,{Backpack},{IngameMenu}");
    }

    [Test]
    public async Task AtTheTop_MoveUpDoesNothing()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Row(library, Backpack).MoveUpCommand.ExecuteAsync(null);

        await Assert.That(library.HasChanges).IsFalse();
    }

    [Test]
    public async Task AnInactiveMod_DoesntMove()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Row(library, "ShowHunger").MoveUpCommand.ExecuteAsync(null);
        await library.MoveAsync(Row(library, "ShowHunger"), Row(library, Backpack));

        await Assert.That(library.HasChanges).IsFalse();
    }

    [Test]
    public async Task ModsMissingFromTheLoadOrder_ComeLast_AndJoinItWhenMoved()
    {
        var library = await RefreshedLibrary(Common.Library.Services.LibraryFixture.Snapshot(
            [Fixture.Mod("A", "A"), Fixture.Mod("B", "B"), Fixture.Mod("C", "C"), Fixture.WithoutManifest("0 Broken")],
            new ModLoadOrder(["C", "A"], [])));

        await Assert.That(ActiveFolders(library)).IsEqualTo("C,A,B");
        await Assert.That(library.Inactive.Rows.Select(row => row.Folder)).IsEquivalentTo(["0 Broken"]);

        await library.MoveAsync(Row(library, "B"), Row(library, "C"));
        await library.SaveCommand.ExecuteAsync(null);

        await Assert.That(FileOrder()).IsEqualTo("B,C,A");
    }
}