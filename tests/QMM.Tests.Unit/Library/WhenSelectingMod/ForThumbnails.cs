using QMM.App.Library.ViewModels;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.Library.WhenSelectingMod;

/// <summary>
/// The details panel's preview image: only the selected mod's thumbnail is loaded, off the UI thread, after the
/// selection changes; a scan decodes nothing.
/// </summary>
public class ForThumbnails : LibraryViewModelTestBase
{
    private readonly ScriptedThumbnailLoader _thumbnails = new();

    private static InstalledMod WithThumbnail(InstalledMod mod) =>
        mod with { ThumbnailPath = Path.Combine(mod.FolderPath, "thumbnail.png") };

    private LibrarySnapshot WithThumbnails() => LibraryFixture.Snapshot(
        [WithThumbnail(Fixture.Mod("A", "A")), WithThumbnail(Fixture.Mod("B", "B")), Fixture.Mod("C", "C")]);

    private Task<LibraryViewModel> Library()
    {
        Builder.Thumbnails = _thumbnails;
        return RefreshedLibrary(WithThumbnails());
    }

    [Test]
    public async Task AScan_LoadsNoThumbnail()
    {
        var library = await Library();
        await library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(_thumbnails.Requests).IsEmpty();
        await Assert.That(library.Details.HasSelectedThumbnail).IsFalse();
    }

    [Test]
    public async Task Selecting_LoadsOnlyThatModsThumbnail_AtTheDetailsPanelsWidth()
    {
        var library = await Library();

        library.Inactive.Select([Row(library, "B")]);

        var request = _thumbnails.Requests.Single();
        await Assert.That(request.Path).IsEqualTo(Row(library, "B").Mod.ThumbnailPath);
        await Assert.That(request.Width).IsEqualTo(480);
        await Assert.That(library.Details.HasSelectedThumbnail).IsTrue().Because("no placeholder while it loads");
    }

    [Test]
    public async Task AModWithoutThumbnail_LoadsNothing_AndShowsThePlaceholder()
    {
        var library = await Library();

        library.Inactive.Select([Row(library, "C")]);

        await Assert.That(_thumbnails.Requests).IsEmpty();
        await Assert.That(library.Details.HasSelectedThumbnail).IsFalse();
        await Assert.That(library.Details.ThumbnailLoading.IsCompleted).IsTrue();
    }

    [Test]
    public async Task AnUnreadableThumbnail_ShowsThePlaceholder()
    {
        var library = await Library();
        library.Inactive.Select([Row(library, "A")]);

        _thumbnails.Requests.Single().Complete(null);
        await library.Details.ThumbnailLoading;

        await Assert.That(library.Details.SelectedThumbnail).IsNull();
        await Assert.That(library.Details.HasSelectedThumbnail).IsFalse();
    }

    [Test]
    public async Task ChangingTheSelection_CancelsThePreviousLoad()
    {
        var library = await Library();
        library.Inactive.Select([Row(library, "A")]);
        var first = _thumbnails.Requests.Single();

        library.Inactive.Select([Row(library, "B")]);

        await Assert.That(first.CancellationToken.IsCancellationRequested).IsTrue();
        await Assert.That(_thumbnails.Requests.Count).IsEqualTo(2);
        await Assert.That(_thumbnails.Requests[1].CancellationToken.IsCancellationRequested).IsFalse();
    }

    [Test]
    public async Task ALateUnreadableResult_DoesNotHideTheNewSelectionsImage()
    {
        var library = await Library();
        library.Inactive.Select([Row(library, "A")]);
        var first = _thumbnails.Requests.Single();
        var firstLoad = library.Details.ThumbnailLoading;
        library.Inactive.Select([Row(library, "B")]);

        first.Complete(null);
        await firstLoad;

        await Assert.That(library.Details.HasSelectedThumbnail).IsTrue();
        await Assert.That(library.Details.ThumbnailLoading.IsCompleted).IsFalse();
    }

    [Test]
    public async Task ARescan_ReloadsTheSelectedModsThumbnail()
    {
        var library = await Library();
        library.Inactive.Select([Row(library, "A")]);
        _thumbnails.Requests.Single().Complete(null);
        await library.Details.ThumbnailLoading;

        await library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(_thumbnails.Requests.Count).IsEqualTo(2).Because("the file may have changed");
        await Assert.That(_thumbnails.Requests[1].Path).IsEqualTo(Row(library, "A").Mod.ThumbnailPath);
    }
}