using QMM.App.Dialogs.Models;
using QMM.App.Operations.Models;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Library.WhenCleaningUpModList;

/// <summary>
/// Mods → Clean up mod list: entries for missing mods are removed only on click.
/// </summary>
public class ForMenuCommand : LibraryViewModelTestBase
{
    private LibrarySnapshot WithStaleEntries() => Common.Library.Services.LibraryFixture.Snapshot(
        [Fixture.Mod("A", "A"), Fixture.Mod("B", "B")],
        new ModLoadOrder(["A", "Gone", "B"], ["Old"]));

    [Test]
    public async Task EntriesForMissingMods_AreRemoved_AndListed()
    {
        var library = await RefreshedLibrary(WithStaleEntries());
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0).Because("a scan never cleans up by itself");

        await library.CleanUpCommand.ExecuteAsync(null);

        await Assert.That(Builder.Guard.Requests[^1]).IsEqualTo(Operation.CleanUpModList);
        await Assert.That(FileOrder()).IsEqualTo("A,B");
        await Assert.That(Builder.ModPrefs.Current!.Disabled).IsEmpty();
        await Assert.That(Row(library, "B").LoadPosition).IsEqualTo(2);
        var dialog = Builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Message).IsEqualTo("Removed 2 entries for mods that aren't installed: Gone, Old.");
    }

    [Test]
    public async Task TheReport_IsShownAfterTheCleanUpStoppedRunning()
    {
        var library = await RefreshedLibrary(WithStaleEntries());
        var scanningAtDialog = true;
        Builder.Dialogs.Showing = _ => scanningAtDialog = library.IsScanning;

        await library.CleanUpCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown).Count().IsEqualTo(1);
        await Assert.That(scanningAtDialog).IsFalse();
    }

    [Test]
    public async Task NothingToRemove_SaysSo()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await library.CleanUpCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(Builder.Dialogs.Shown.Single().Message).Contains("Nothing was changed");
    }

    [Test]
    public async Task AnEmptyScan_RemovesNothing()
    {
        var library = await RefreshedLibrary(WithStaleEntries());
        Builder.LibraryLoader.Snapshot = LibrarySnapshot.Empty;

        await library.CleanUpCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(Builder.Dialogs.Shown.Single().Kind).IsEqualTo(DialogKind.Error);
    }

    [Test]
    public async Task ARefusedGuard_ChangesNothing()
    {
        var library = await RefreshedLibrary(WithStaleEntries());
        Builder.Guard.Decision = GuardDecision.Refused;

        await library.CleanUpCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
    }

    [Test]
    public async Task ItIsTheMenuItemsCommand()
    {
        var viewModel = Builder.Build();

        await Assert.That(viewModel.ModsMenu.CleanUpModListCommand).IsSameReferenceAs(viewModel.Library.CleanUpCommand);
    }
}