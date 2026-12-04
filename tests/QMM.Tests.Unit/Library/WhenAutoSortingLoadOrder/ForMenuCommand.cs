using QMM.App.Dialogs.Models;
using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Library.WhenAutoSortingLoadOrder;

/// <summary>
/// Mods → Auto-sort load order; spec acceptance tests 9 and 2.
/// </summary>
public class ForMenuCommand : LibraryViewModelTestBase
{
    [Test]
    public async Task ModConfigMenu_MovesBeforeTheIngameMenu_AsAStagedChange()
    {
        var library = await RefreshedLibrary(Fixture.ObservedMcmOrder());
        await Assert.That(Row(library, "blvcknwh1te_QM_MCM_IngameMenu").HasWarning).IsTrue();

        await library.AutoSortCommand.ExecuteAsync(null);

        await Assert.That(ActiveFolders(library))
            .IsEqualTo("3348894966 Double Backpack Size,3469678797 Mod Configuration Menu,blvcknwh1te_QM_MCM_IngameMenu,ShowHunger");
        await Assert.That(library.WarningCount).IsEqualTo(0);
        await Assert.That(library.HasChanges).IsTrue();
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0).Because("Save writes it");
        await Assert.That(Builder.Dialogs.Shown).IsEmpty();

        await library.SaveCommand.ExecuteAsync(null);

        await Assert.That(FileOrder()).IsEqualTo("DoubleBackpackSize,Crynano_ModConfigMenu,blvcknwh1te_QM_MCM_IngameMenu,ShowHunger");
        await Assert.That(library.HasChanges).IsFalse();
    }

    private static string ActiveFolders(QMM.App.Library.ViewModels.LibraryViewModel library) =>
        string.Join(",", library.Active.Rows.Select(row => row.Folder));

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
    public async Task Restore_UndoesIt()
    {
        var library = await RefreshedLibrary(Fixture.ObservedMcmOrder());
        await library.AutoSortCommand.ExecuteAsync(null);

        library.RestoreCommand.Execute(null);

        await Assert.That(ActiveFolders(library))
            .IsEqualTo("3348894966 Double Backpack Size,blvcknwh1te_QM_MCM_IngameMenu,3469678797 Mod Configuration Menu,ShowHunger");
        await Assert.That(library.HasChanges).IsFalse();
    }

    [Test]
    public async Task ItIsTheMenuItemsCommand()
    {
        var viewModel = Builder.Build();

        await Assert.That(viewModel.ModsMenu.AutoSortLoadOrderCommand).IsSameReferenceAs(viewModel.Library.AutoSortCommand);
        await Assert.That(viewModel.ModsMenu.CleanUpModListCommand).IsSameReferenceAs(viewModel.Library.CleanUpCommand);
    }
}