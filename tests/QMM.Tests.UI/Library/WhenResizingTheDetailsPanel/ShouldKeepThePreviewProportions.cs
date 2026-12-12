using System.IO.Abstractions.TestingHelpers;

using Avalonia;
using Avalonia.Controls;

using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenResizingTheDetailsPanel;

/// <summary>
/// Issue #139: the selected mod's preview keeps its proportions, is never enlarged and stays centred in its framed box,
/// whatever the window's size: small, the default, maximized on a wide screen, and back. Before the fix it filled a
/// fixed-height box of the panel's width, so a wide panel showed only a thin strip of it. Runs headless on Windows and
/// Linux.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldKeepThePreviewProportions
{
    private const double Tolerance = 1;

    private static readonly Size[] WindowSizes = [new(1280, 800), new(3840, 1600), new(960, 700), new(1280, 800)];

    private readonly HeadlessSession _session;

    public ShouldKeepThePreviewProportions(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    [Arguments(800, 400)]
    [Arguments(400, 400)]
    [Arguments(300, 600)]
    public async Task AtEveryWindowSize(int width, int height)
    {
        var shown = await _session.Dispatch(async () =>
        {
            var fixture = new LibraryFixture();
            var mod = fixture.Mod("A", "A");
            mod = mod with { ThumbnailPath = Path.Combine(mod.FolderPath, "thumbnail.png") };
            var builder = new MainWindowViewModelBuilder().UseLibrary(LibraryFixture.Snapshot([mod]));
            builder.FileSystem.AddFile(mod.ThumbnailPath, new MockFileData(new SampleThumbnail(width, height).PngBytes()));
            var library = await LibraryWindow.ShowAsync(builder);
            var viewModel = library.ViewModel.Library;
            viewModel.Inactive.Select([viewModel.Mods.Single()]);
            await viewModel.Details.ThumbnailLoading;

            var results = new List<Shown>();
            foreach (var size in WindowSizes)
            {
                library.Window.Width = size.Width;
                library.Window.Height = size.Height;
                LibraryWindow.Settle(library.Window);
                results.Add(Measure(library));
            }

            library.Window.Close();
            return results;
        });

        foreach (var preview in shown)
        {
            var image = preview.Image;
            await Assert.That(image.Width / image.Height).IsEqualTo((double)width / height).Within(0.02);
            await Assert.That(image.Width).IsLessThanOrEqualTo(preview.Pixels.Width + Tolerance);
            await Assert.That(image.Height).IsLessThanOrEqualTo(preview.Box.Height + Tolerance);
            await Assert.That(image.Left).IsGreaterThanOrEqualTo(preview.Box.Left - Tolerance);
            await Assert.That(image.Right).IsLessThanOrEqualTo(preview.Box.Right + Tolerance);
            await Assert.That(image.Center.X).IsEqualTo(preview.Box.Center.X).Within(Tolerance);
            await Assert.That(image.Center.Y).IsEqualTo(preview.Box.Center.Y).Within(Tolerance);
            await Assert.That(preview.FrameVisible).IsTrue();
        }

        await Assert.That(shown[^1]).IsEqualTo(shown[0]).Because("returning to the first size shows the preview as before");
    }

    // The image and its box in window coordinates, and the decoded bitmap's size.
    private static Shown Measure(LibraryWindow library)
    {
        var image = library.Find<Image>("Details.Thumbnail");
        var box = library.Find<Panel>("Details.ThumbnailBox");
        var frame = library.Find<Border>("Details.ThumbnailFrame");
        Rect InWindow(Control control) => new(
            control.TranslatePoint(default, library.Window) ?? throw new InvalidOperationException("Not in the window."),
            control.Bounds.Size);
        return new Shown(InWindow(image), InWindow(box), image.Source!.Size, frame.IsEffectivelyVisible);
    }

    private sealed record Shown(Rect Image, Rect Box, Size Pixels, bool FrameVisible);
}