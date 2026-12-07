using QMM.App.Dialogs.Models;
using QMM.App.Shell.Services;
using QMM.Core.ModLists.Models;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.ModLists.WhenUsingModListMenu;

/// <summary>
/// Spec "Mod lists": a <c>modlists.json</c> that couldn't be used becomes a status-bar note, and one that a newer QMM
/// wrote or that couldn't be read is never written over by Save.
/// </summary>
public class ForAFileThatCouldntBeRead : ModListMenuTestBase
{
    private const string Problem = "The mod lists couldn't be read: The file is locked. The mod lists aren't saved until QMM is restarted.";

    [Test]
    public async Task TheProblem_BecomesAStatusNote_AndSaveDoesntWriteTheFile()
    {
        Builder.ModLists.LoadResult = new ModListsLoadResult(ModListsDocument.Empty, ModListsLoadStatus.Unreadable, Problem);
        var notes = new StatusNotes(new ImmediateUiDispatcher());
        Library = await RefreshedLibrary(Fixture.ExistingInstall());
        var menu = Builder.BuildModLists(Library, notes: notes);
        await menu.LoadAsync();

        await Row(Library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);
        await Library.SaveCommand.ExecuteAsync(null);

        await Assert.That(notes.Notes).Contains(Problem);
        await Assert.That(Builder.ModLists.SaveCount).IsEqualTo(0);
        await Assert.That(Builder.Dialogs.Shown.Any(dialog => dialog.Kind == DialogKind.Error)).IsFalse();
        await Assert.That(menu.CurrentName).IsEqualTo("Default");
    }
}