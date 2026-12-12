using QMM.App.Library.ViewModels;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenKeepingOneDuplicate;

/// <summary>
/// Spec acceptance test 6: "keep one" for the duplicate <c>Crynano_ModConfigMenu</c>.
/// </summary>
public class ShouldRemoveTheOtherCopies : LibraryViewModelTestBase
{
    // The details panel's "Keep this copy" acts on the selected duplicate.
    private static Task Keep(LibraryViewModel library, string folder)
    {
        library.SelectedMod = library.Mods.Single(row => row.Folder == folder);
        return library.Details.KeepThisCopyCommand.ExecuteAsync(null);
    }

    [Test]
    public async Task ThroughTheRemovalWorkflow_ThenScanAgain()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Keep(library, "3469678797 Mod Configuration Menu");

        await Assert.That(Builder.Removal.BatchRequests.SelectMany(mods => mods).Select(mod => mod.Folder)).IsEquivalentTo(["MCM"]);
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(2);
    }
}