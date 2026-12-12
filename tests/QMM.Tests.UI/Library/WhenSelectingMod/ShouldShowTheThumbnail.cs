using System.IO.Abstractions.TestingHelpers;

using Avalonia.Controls;
using Avalonia.Media.Imaging;

using QMM.Core.Library.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenSelectingMod;

/// <summary>
/// The details panel shows the selected mod's preview image, loaded off the UI thread; an image that arrives after
/// the selection moved on is dropped and disposed, and a replaced image is disposed.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowTheThumbnail
{
    private readonly HeadlessSession _session;
    private readonly SampleThumbnail _sample = new();
    private readonly LibraryFixture _fixture = new();

    public ShouldShowTheThumbnail(HeadlessSession session)
    {
        _session = session;
    }

    // A disposed bitmap's pixels can't be read any more.
    private static bool IsDisposed(Bitmap bitmap)
    {
        try
        {
            _ = bitmap.PixelSize;
            return false;
        }
        catch (ObjectDisposedException)
        {
            return true;
        }
    }

    private static InstalledMod WithThumbnail(InstalledMod mod) =>
        mod with { ThumbnailPath = Path.Combine(mod.FolderPath, "thumbnail.png") };

    private MainWindowViewModelBuilder Builder() => new MainWindowViewModelBuilder().UseLibrary(
        LibraryFixture.Snapshot([WithThumbnail(_fixture.Mod("A", "A")), WithThumbnail(_fixture.Mod("B", "B"))]));

    [Test]
    public async Task InTheDetailsPanel_DecodedForItsWidth()
    {
        var (visible, width, placeholder) = await _session.Dispatch(async () =>
        {
            var builder = Builder();
            var path = builder.LibraryLoader.Snapshot.Mods[0].ThumbnailPath!;
            builder.FileSystem.AddFile(path, new MockFileData(new SampleThumbnail(800, 400).PngBytes()));
            var library = await LibraryWindow.ShowAsync(builder);
            var viewModel = library.ViewModel.Library;

            viewModel.Inactive.Select([viewModel.Mods.Single(row => row.Folder == "A")]);
            await viewModel.Details.ThumbnailLoading;
            LibraryWindow.Settle(library.Window);

            var image = library.Find<Image>("Details.Thumbnail");
            var result = (
                image.IsEffectivelyVisible,
                (image.Source as Bitmap)?.PixelSize.Width,
                library.Find<TextBlock>("Details.NoThumbnail").IsEffectivelyVisible);
            library.Window.Close();
            return result;
        });

        await Assert.That(visible).IsTrue();
        await Assert.That(width).IsEqualTo(480);
        await Assert.That(placeholder).IsFalse();
    }

    [Test]
    public async Task NotWhenItArrivesAfterTheSelectionMovedOn()
    {
        var (lateShown, lateDisposed, currentShown, currentDisposedAfterMove) = await _session.Dispatch(async () =>
        {
            var builder = Builder();
            var thumbnails = new ScriptedThumbnailLoader();
            builder.Thumbnails = thumbnails;
            var library = await LibraryWindow.ShowAsync(builder);
            var viewModel = library.ViewModel.Library;
            var late = _sample.CreateBitmap();
            var current = _sample.CreateBitmap();

            viewModel.Inactive.Select([viewModel.Mods.Single(row => row.Folder == "A")]);
            var firstLoad = viewModel.Details.ThumbnailLoading;
            viewModel.Inactive.Select([viewModel.Mods.Single(row => row.Folder == "B")]);
            thumbnails.Requests[0].Complete(late);
            await firstLoad;
            var lateResult = (ReferenceEquals(viewModel.Details.SelectedThumbnail, late), IsDisposed(late));

            thumbnails.Requests[1].Complete(current);
            await viewModel.Details.ThumbnailLoading;
            var currentResult = ReferenceEquals(viewModel.Details.SelectedThumbnail, current);
            viewModel.Inactive.Select([viewModel.Mods.Single(row => row.Folder == "A")]);
            var disposed = IsDisposed(current);
            library.Window.Close();
            return (lateResult.Item1, lateResult.Item2, currentResult, disposed);
        });

        await Assert.That(lateShown).IsFalse();
        await Assert.That(lateDisposed).IsTrue();
        await Assert.That(currentShown).IsTrue();
        await Assert.That(currentDisposedAfterMove).IsTrue().Because("selecting another mod releases the shown image");
    }

    [Test]
    public async Task AfterARescan_UntilTheReloadedImageArrives()
    {
        var (keptDuringReload, oldDisposed, newShown) = await _session.Dispatch(async () =>
        {
            var builder = Builder();
            var thumbnails = new ScriptedThumbnailLoader();
            builder.Thumbnails = thumbnails;
            var library = await LibraryWindow.ShowAsync(builder);
            var viewModel = library.ViewModel.Library;
            var before = _sample.CreateBitmap();
            var after = _sample.CreateBitmap();
            viewModel.Inactive.Select([viewModel.Mods.Single(row => row.Folder == "A")]);
            thumbnails.Requests[0].Complete(before);
            await viewModel.Details.ThumbnailLoading;

            await viewModel.RefreshCommand.ExecuteAsync(null);
            var kept = ReferenceEquals(viewModel.Details.SelectedThumbnail, before) && !IsDisposed(before);
            thumbnails.Requests[1].Complete(after);
            await viewModel.Details.ThumbnailLoading;
            var result = (kept, IsDisposed(before), ReferenceEquals(viewModel.Details.SelectedThumbnail, after));
            library.Window.Close();
            return result;
        });

        await Assert.That(keptDuringReload).IsTrue();
        await Assert.That(oldDisposed).IsTrue();
        await Assert.That(newShown).IsTrue();
    }
}