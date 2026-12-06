using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

using QMM.App.Theme.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Theme.WhenDrawingIcons;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldStrokeTheGeometry
{
    private readonly HeadlessSession _session;

    public ShouldStrokeTheGeometry(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task InTheInheritedForeground()
    {
        var redPixels = await _session.Dispatch(() =>
        {
            var icon = new LucideIcon
            {
                Width = 48,
                Height = 48,
                Data = (Geometry)Application.Current!.FindResource("Icon.Plus")!
            };
            var window = new Window
            {
                Width = 64,
                Height = 64,
                Background = Brushes.White,
                Content = new Border { Child = icon },
            };
            window.SetValue(TextBlock.ForegroundProperty, Brushes.Red);
            window.Show();
            Dispatcher.UIThread.RunJobs();
            using Bitmap frame = window.CaptureRenderedFrame()
                ?? throw new InvalidOperationException("The headless window rendered no frame.");
            var pixels = GoldenScreenshot.ReadPixels(frame);
            window.Close();
            return Enumerable.Range(0, pixels.Length / 4)
                .Count(i => pixels[(i * 4) + 2] > 200 && pixels[(i * 4) + 1] < 60 && pixels[(i * 4) + 0] < 60);
        });

        // A plus sign of two 4-pixel strokes, 28 pixels long, on a 48-pixel icon.
        await Assert.That(redPixels).IsGreaterThan(150);
    }

    [Test]
    public async Task EveryIconResource_IsAGeometry()
    {
        var notGeometry = await _session.Dispatch(() =>
        {
            string[] names =
            [
                "Search", "Plus", "Refresh", "Play", "Save", "Settings", "Download", "Alert", "Github", "Folder",
                "Package", "Cloud", "Update", "Grip", "ChevronDown", "Right", "Left", "Sort", "Undo", "Log",
                "External", "Trash", "X", "Layers", "Compass", "Link", "Back", "Forward", "Home", "Check", "Minus",
                "ChevronUp", "Copy",
            ];
            return names.Where(name => Application.Current!.FindResource($"Icon.{name}") is not Geometry).ToList();
        });

        await Assert.That(notGeometry).IsEmpty();
    }
}