using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Library.WhenShowingModDetails;

/// <summary>
/// The details panel loads only the shown mod's thumbnail, keeps it while the same folder is shown again (a rescan),
/// and releases it when disposed.
/// </summary>
public class ForThumbnailLifetime : ModDetailsTestBase
{
    private InstalledMod WithThumbnail(string folder) =>
        Fixture.Mod(folder, folder) with { ThumbnailPath = Path.Combine(Path.GetTempPath(), folder, "thumbnail.png") };

    [Test]
    public async Task ShowingTheSameFolderAgain_ReloadsWithoutHidingTheImage()
    {
        var details = CreateDetails();
        details.Show(AddRow(WithThumbnail("A")));
        Thumbnails.Requests[0].Complete(null);
        await details.ThumbnailLoading;
        await Assert.That(details.HasSelectedThumbnail).IsFalse();

        var again = AddRow(WithThumbnail("A"));
        details.Show(again);

        // A new folder would show the image area at once; the same folder keeps what is shown until the load ends.
        await Assert.That(details.HasSelectedThumbnail).IsFalse();
        await Assert.That(Thumbnails.Requests.Count).IsEqualTo(2).Because("the file may have changed");
        await Assert.That(Thumbnails.Requests[1].Path).IsEqualTo(again.Mod.ThumbnailPath);
        await Assert.That(details.ThumbnailLoading.IsCompleted).IsFalse();
    }

    [Test]
    public async Task Disposing_CancelsTheRunningLoad_AndClearsTheSelection()
    {
        var details = CreateDetails();
        details.Show(AddRow(WithThumbnail("A")));
        var load = details.ThumbnailLoading;

        details.Dispose();
        Thumbnails.Requests[0].Complete(null);
        await load;

        await Assert.That(Thumbnails.Requests[0].CancellationToken.IsCancellationRequested).IsTrue();
        await Assert.That(details.SelectedMod).IsNull();
        await Assert.That(details.HasSelectedThumbnail).IsFalse();
        await Assert.That(details.SelectedThumbnail).IsNull();
    }
}