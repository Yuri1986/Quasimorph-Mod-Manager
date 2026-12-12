using System.Globalization;

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Shell.Views;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Queue.WhenUpdatingMods;

/// <summary>
/// Spec "Mod updates": with more update tiles than fit in the strip, the tiles keep their normal height and scroll,
/// instead of being squeezed into overlapping rows (55 mods made the strip unreadable).
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldScrollALongListOfUpdates
{
    private const int ModCount = 55;

    private readonly HeadlessSession _session;

    public ShouldScrollALongListOfUpdates(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task WithRowsAtTheirNormalHeight()
    {
        var (viewportHeight, extentHeight, firstTileHeight, rowTops, tileHeights) = await _session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder();
            var viewModel = builder.Build();
            await viewModel.Queue.LoadAsync();
            var window = new MainWindow { DataContext = viewModel };
            window.Show();
            for (var index = 1; index <= ModCount; index++)
            {
                builder.UpdateStrip.Report(new ModUpdateItemProgress(
                    "workshop:" + index.ToString(CultureInfo.InvariantCulture),
                    "A rather long mod name that needs trimming in a tile number " + index.ToString(CultureInfo.InvariantCulture),
                    ModUpdateItemKind.Workshop,
                    ModUpdateItemStage.Waiting));
            }

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var controls = window.GetVisualDescendants().OfType<Control>().ToList();
            var scroll = (ScrollViewer)controls.Single(control => AutomationProperties.GetAutomationId(control) == "Queue.Updates.Scroll");
            var list = controls.Single(control => AutomationProperties.GetAutomationId(control) == "Queue.Updates.List");
            var tiles = controls
                .Where(control => AutomationProperties.GetAutomationId(control)?.StartsWith("Queue.Update.workshop:", StringComparison.Ordinal) == true)
                .ToList();
            var tops = tiles
                .Select(tile => tile.TranslatePoint(default, list)!.Value.Y)
                .Distinct()
                .Order()
                .ToList();
            var heights = tiles.Select(tile => tile.Bounds.Height).Distinct().ToList();
            var first = tiles[0].Bounds.Height;
            var result = (scroll.Viewport.Height, scroll.Extent.Height, first, tops, heights);
            builder.UpdateStrip.Clear();
            window.Close();
            return result;
        });

        await Assert.That(viewportHeight).IsLessThanOrEqualTo(150);
        await Assert.That(extentHeight).IsGreaterThan(viewportHeight).Because("the tiles that don't fit scroll");
        await Assert.That(tileHeights.Count).IsEqualTo(1).Because("every tile has the same normal height");
        await Assert.That(firstTileHeight).IsGreaterThanOrEqualTo(20);
        await Assert.That(rowTops.Count).IsEqualTo((ModCount + 2) / 3);
        for (var row = 1; row < rowTops.Count; row++)
        {
            await Assert.That(rowTops[row] - rowTops[row - 1]).IsGreaterThanOrEqualTo(firstTileHeight)
                .Because("rows don't overlap");
        }
    }
}