using QMM.App.Operations.Models;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Library.WhenReordering;

/// <summary>
/// Drag and drop and Move up / Move down write <c>Order</c> (spec "Load order"); spec acceptance test 2 for the guard.
/// </summary>
public class ForMoves : LibraryViewModelTestBase
{
    // Order: DoubleBackpackSize, Crynano_ModConfigMenu (two folders), blvcknwh1te_QM_MCM_IngameMenu, ShowHunger.
    private const string Backpack = "3348894966 Double Backpack Size";
    private const string Mcm = "3469678797 Mod Configuration Menu";
    private const string IngameMenu = "blvcknwh1te_QM_MCM_IngameMenu";

    [Test]
    public async Task TheListFollowsTheLoadOrder()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(Folders(library)).IsEqualTo($"{Backpack},{Mcm},MCM,{IngameMenu},ShowHunger");
    }

    [Test]
    public async Task DraggingDown_PutsTheModAfterTheTarget()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await library.MoveAsync(Row(library, Backpack), Row(library, IngameMenu));

        await Assert.That(Builder.Guard.Requests[^1]).IsEqualTo(Operation.Reorder);
        await Assert.That(FileOrder()).IsEqualTo("Crynano_ModConfigMenu,blvcknwh1te_QM_MCM_IngameMenu,DoubleBackpackSize,ShowHunger");
        await Assert.That(Folders(library)).IsEqualTo($"{Mcm},MCM,{IngameMenu},{Backpack},ShowHunger");
        await Assert.That(Row(library, Backpack).LoadPosition).IsEqualTo(3);
        await Assert.That(Row(library, "MCM").LoadPosition).IsEqualTo(1);
    }

    [Test]
    public async Task DraggingUp_PutsTheModBeforeTheTarget()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await library.MoveAsync(Row(library, "ShowHunger"), Row(library, Mcm));

        await Assert.That(FileOrder()).IsEqualTo("DoubleBackpackSize,ShowHunger,Crynano_ModConfigMenu,blvcknwh1te_QM_MCM_IngameMenu");
    }

    [Test]
    public async Task MovingADependentBeforeItsDependency_ShowsTheProblem()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await library.MoveAsync(Row(library, IngameMenu), Row(library, Backpack));

        await Assert.That(library.Problems.Select(problem => problem.Problem.Kind)).Contains(ModProblemKind.LoadsBeforeDependency);
    }

    [Test]
    public async Task TheSelectionStaysOnTheMovedRow()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var row = Row(library, "ShowHunger");
        library.SelectedMod = row;

        await row.MoveUpCommand.ExecuteAsync(null);

        await Assert.That(library.SelectedMod).IsSameReferenceAs(row);
    }

    [Test]
    public async Task MoveUp_PassesBothCopiesOfADuplicate()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Row(library, IngameMenu).MoveUpCommand.ExecuteAsync(null);

        await Assert.That(FileOrder()).IsEqualTo("DoubleBackpackSize,blvcknwh1te_QM_MCM_IngameMenu,Crynano_ModConfigMenu,ShowHunger");
    }

    [Test]
    public async Task MoveDown_GoesOnePlaceLater()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Row(library, Backpack).MoveDownCommand.ExecuteAsync(null);

        await Assert.That(FileOrder()).IsEqualTo("Crynano_ModConfigMenu,DoubleBackpackSize,blvcknwh1te_QM_MCM_IngameMenu,ShowHunger");
    }

    [Test]
    public async Task AtTheTop_MoveUpDoesNothing()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Row(library, Backpack).MoveUpCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(Builder.Guard.Requests).IsEquivalentTo([Operation.Scan]);
    }

    [Test]
    public async Task ARefusedGuard_ChangesNothing()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        Builder.Guard.Decision = GuardDecision.Refused;

        await library.MoveAsync(Row(library, Backpack), Row(library, "ShowHunger"));
        await Row(library, "ShowHunger").MoveUpCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(Folders(library)).IsEqualTo($"{Backpack},{Mcm},MCM,{IngameMenu},ShowHunger");
        await Assert.That(Builder.Guard.Requests.Count(request => request == Operation.Reorder)).IsEqualTo(2);
    }

    [Test]
    public async Task ModsMissingFromTheLoadOrder_ComeLast_AndJoinItWhenMoved()
    {
        var library = await RefreshedLibrary(LibraryFixtureSnapshot(
            [Fixture.Mod("A", "A"), Fixture.Mod("B", "B"), Fixture.Mod("C", "C"), Fixture.WithoutManifest("0 Broken")],
            new ModLoadOrder(["C", "A"], [])));

        await Assert.That(Folders(library)).IsEqualTo("C,A,B,0 Broken");
        await Assert.That(Row(library, "B").LoadPositionText).IsEqualTo("—");

        await library.MoveAsync(Row(library, "B"), Row(library, "C"));

        await Assert.That(FileOrder()).IsEqualTo("B,C,A");
        await Assert.That(Folders(library)).IsEqualTo("B,C,A,0 Broken");
    }

    private static LibrarySnapshot LibraryFixtureSnapshot(IReadOnlyList<InstalledMod> mods, ModLoadOrder loadOrder) =>
        Common.Library.Services.LibraryFixture.Snapshot(mods, loadOrder);
}