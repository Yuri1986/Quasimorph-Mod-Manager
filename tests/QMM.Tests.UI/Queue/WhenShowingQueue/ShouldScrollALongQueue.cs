using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Shell.Views;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.UI.Queue.WhenShowingQueue;

/// <summary>
/// Spec "Download queue": with more queued mods than fit in the strip, the tiles keep their normal height and scroll,
/// instead of being squeezed into overlapping rows.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldScrollALongQueue
{
    private const int ModCount = 55;

    private readonly HeadlessSession _session;

    public ShouldScrollALongQueue(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task WithRowsAtTheirNormalHeight()
    {
        var (viewportHeight, extentHeight, tileHeights, rowTops) = await _session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder();
            builder.Queue.With([.. Enumerable.Range(1, ModCount)
                .Select(index => new QueueEntry(
                    new WorkshopModSource(3000000000UL + (ulong)index),
                    "A rather long mod name that needs trimming in a tile number " + index,
                    null,
                    FakeClock.DefaultStart,
                    null))]);
            var viewModel = builder.Build();
            await viewModel.Queue.LoadAsync();
            var window = new MainWindow { DataContext = viewModel };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var controls = window.GetVisualDescendants().OfType<Control>().ToList();
            var list = (ListBox)controls.Single(control => AutomationProperties.GetAutomationId(control) == "Queue.List");
            var scroll = list.GetVisualDescendants().OfType<ScrollViewer>().First();
            var tiles = controls
                .Where(control => AutomationProperties.GetAutomationId(control)?.StartsWith("Queue.Entry.3", StringComparison.Ordinal) == true)
                .ToList();
            var tops = tiles.Select(tile => tile.TranslatePoint(default, list)!.Value.Y).Distinct().Order().ToList();
            var heights = tiles.Select(tile => tile.Bounds.Height).Distinct().ToList();
            var result = (scroll.Viewport.Height, scroll.Extent.Height, heights, tops);
            window.Close();
            return result;
        });

        await Assert.That(viewportHeight).IsLessThanOrEqualTo(150);
        await Assert.That(extentHeight).IsGreaterThan(viewportHeight).Because("the tiles that don't fit scroll");
        await Assert.That(tileHeights.Count).IsEqualTo(1).Because("every tile has the same normal height");
        await Assert.That(tileHeights[0]).IsGreaterThanOrEqualTo(20);
        for (var row = 1; row < rowTops.Count; row++)
        {
            await Assert.That(rowTops[row] - rowTops[row - 1]).IsGreaterThanOrEqualTo(tileHeights[0])
                .Because("rows don't overlap");
        }
    }
}