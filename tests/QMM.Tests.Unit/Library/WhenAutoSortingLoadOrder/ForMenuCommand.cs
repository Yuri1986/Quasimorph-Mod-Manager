using QMM.App.Dialogs.Models;
using QMM.App.Operations.Models;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Library.WhenAutoSortingLoadOrder;

/// <summary>
/// Mods → Auto-sort load order; spec acceptance tests 9 and 2.
/// </summary>
public class ForMenuCommand : LibraryViewModelTestBase
{
    [Test]
    public async Task ModConfigMenu_MovesBeforeTheIngameMenu()
    {
        var library = await RefreshedLibrary(Fixture.ObservedMcmOrder());
        await Assert.That(library.Problems.Select(problem => problem.Problem.Kind)).Contains(ModProblemKind.LoadsBeforeDependency);

        await library.AutoSortCommand.ExecuteAsync(null);

        await Assert.That(Builder.Guard.Requests[^1]).IsEqualTo(Operation.Reorder);
        await Assert.That(FileOrder()).IsEqualTo("DoubleBackpackSize,Crynano_ModConfigMenu,blvcknwh1te_QM_MCM_IngameMenu,ShowHunger");
        await Assert.That(Folders(library))
            .IsEqualTo("3348894966 Double Backpack Size,3469678797 Mod Configuration Menu,blvcknwh1te_QM_MCM_IngameMenu,ShowHunger");
        await Assert.That(library.Problems).IsEmpty();
        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(2).Because("auto-sort works on a fresh scan");
    }

    [Test]
    public async Task ASortedOrder_IsLeftAlone_AndSaysSo()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await library.AutoSortCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(Builder.Dialogs.Shown.Single().Kind).IsEqualTo(DialogKind.Information);
    }

    [Test]
    public async Task ACycle_IsReported_AndNothingChanges()
    {
        var library = await RefreshedLibrary(Common.Library.Services.LibraryFixture.Snapshot(
            [Fixture.Mod("A", "A", dependencies: ["B"]), Fixture.Mod("B", "B", dependencies: ["A"])],
            new ModLoadOrder(["A", "B"], [])));

        await library.AutoSortCommand.ExecuteAsync(null);

        var dialog = Builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Message).Contains("A → B → A");
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
    }

    [Test]
    public async Task ARefusedGuard_ChangesNothing()
    {
        var library = await RefreshedLibrary(Fixture.ObservedMcmOrder());
        Builder.Guard.Decision = GuardDecision.Refused;

        await library.AutoSortCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(1);
    }

    [Test]
    public async Task ItIsTheMenuItemsCommand()
    {
        var viewModel = Builder.Build();

        await Assert.That(viewModel.ModsMenu.AutoSortLoadOrderCommand).IsSameReferenceAs(viewModel.Library.AutoSortCommand);
        await Assert.That(viewModel.ModsMenu.CleanUpModListCommand).IsSameReferenceAs(viewModel.Library.CleanUpCommand);
    }
}