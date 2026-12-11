using QMM.App.Dialogs.Models;
using QMM.App.Operations.Models;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Library.WhenStagingLoadOrder;

/// <summary>
/// Spec "Enable, disable and load order": Save writes the staged load order to <c>modprefs.json</c> (acceptance test 8),
/// through the guard (test 2); Restore drops the staged changes.
/// </summary>
public class ForSaveAndRestore : LibraryViewModelTestBase
{
    private const string Backpack = "3348894966 Double Backpack Size";

    [Test]
    public async Task Save_WritesTheStagedOrder_ActiveFirst()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        await Row(library, Backpack).ToggleActiveCommand.ExecuteAsync(null);
        await Row(library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);

        await library.SaveCommand.ExecuteAsync(null);

        await Assert.That(Builder.Guard.Requests[^1]).IsEqualTo(Operation.EnableDisable);
        await Assert.That(Builder.ModPrefs.Current!.Disabled).IsEquivalentTo(["DoubleBackpackSize"]);
        await Assert.That(FileOrder())
            .IsEqualTo("Crynano_ModConfigMenu,blvcknwh1te_QM_MCM_IngameMenu,ShowHunger,DoubleBackpackSize");
        await Assert.That(library.HasChanges).IsFalse();
        await Assert.That(library.SaveText).IsEqualTo("Applied");
        await Assert.That(library.SaveCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task Save_RefusedByTheGuard_KeepsTheChanges()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        await Row(library, Backpack).ToggleActiveCommand.ExecuteAsync(null);
        Builder.Guard.Decision = GuardDecision.Refused;

        await Assert.That(await library.SaveChangesAsync()).IsFalse();

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(library.HasChanges).IsTrue();
    }

    [Test]
    public async Task AnUnreadableModPrefs_ShowsAnError_AndKeepsTheChanges()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        await Row(library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);
        Builder.ModPrefs.Failure = new ModPrefsUnreadableException("modprefs.json", "it isn't valid JSON");

        await library.SaveCommand.ExecuteAsync(null);

        var dialog = Builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Message).Contains("it isn't valid JSON");
        await Assert.That(library.HasChanges).IsTrue();
        await Assert.That(Row(library, "ShowHunger").IsActive).IsTrue();
    }

    [Test]
    public async Task Restore_PutsBackTheSavedOrder()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        await Row(library, Backpack).ToggleActiveCommand.ExecuteAsync(null);
        await Row(library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);

        library.RestoreCommand.Execute(null);

        await Assert.That(Row(library, Backpack).IsActive).IsTrue();
        await Assert.That(Row(library, "ShowHunger").IsActive).IsFalse();
        await Assert.That(library.HasChanges).IsFalse();
        await Assert.That(library.RestoreCommand.CanExecute(null)).IsFalse();
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
    }

    [Test]
    public async Task ARescan_KeepsTheStagedChanges()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        await Row(library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);

        await library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(Row(library, "ShowHunger").IsActive).IsTrue();
        await Assert.That(library.HasChanges).IsTrue();
    }

    [Test]
    public async Task CleanUp_RefusesWhileChangesAreUnsaved()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        await Row(library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);

        await library.CleanUpCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown.Single().Message).Contains("Apply or discard");
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
    }
}