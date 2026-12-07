namespace QMM.Tests.Unit.Library.WhenShowingModDetails;

/// <summary>
/// The details panel follows the selection across a rescan: it shows the new row of the same folder, and nothing once
/// the folder is gone.
/// </summary>
public class ForARescan : LibraryViewModelTestBase
{
    [Test]
    public async Task KeepsTheSelectedFolder_OnItsNewRow()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var before = Row(library, "ShowHunger");
        library.SelectedMod = before;

        await library.RefreshCommand.ExecuteAsync(null);

        var after = Row(library, "ShowHunger");
        await Assert.That(after).IsNotSameReferenceAs(before);
        await Assert.That(library.Details.SelectedMod).IsSameReferenceAs(after);
    }

    [Test]
    public async Task ClearsWhenTheFolderIsGone()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.SelectedMod = Row(library, "ShowHunger");
        var snapshot = Fixture.ExistingInstall();
        Builder.LibraryLoader.Snapshot = snapshot with { Mods = [.. snapshot.Mods.Where(mod => mod.Folder != "ShowHunger")] };

        await library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(library.Mods.Any(row => row.Folder == "ShowHunger")).IsFalse();
        await Assert.That(library.Details.SelectedMod).IsNull();
        await Assert.That(library.Details.HasSelectedMod).IsFalse();
    }
}