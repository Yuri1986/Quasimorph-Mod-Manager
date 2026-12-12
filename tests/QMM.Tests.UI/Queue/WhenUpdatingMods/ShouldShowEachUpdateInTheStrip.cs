using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Queue.Views;
using QMM.App.Shell.Views;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Queue.WhenUpdatingMods;

/// <summary>
/// Spec "Mod updates": each mod being updated shows as a tile of the download strip, which shows even with an empty
/// queue and hides again when the updates are done.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowEachUpdateInTheStrip
{
    private readonly HeadlessSession _session;

    public ShouldShowEachUpdateInTheStrip(HeadlessSession session)
    {
        _session = session;
    }

    private static string Texts(Control control) => string.Join(
        " | ",
        control.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible)
            .Select(text => text.Text).Where(text => !string.IsNullOrEmpty(text)));

    [Test]
    public async Task AndHideItWhenDone()
    {
        var (stripBefore, tiles, queuePartShown, stripAfter) = await _session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder();
            var viewModel = builder.Build();
            await viewModel.Queue.LoadAsync();
            var window = new MainWindow { DataContext = viewModel };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var strip = window.GetVisualDescendants().OfType<DownloadQueueView>().Single();
            var before = strip.IsEffectivelyVisible;

            builder.UpdateStrip.Report(new ModUpdateItemProgress("workshop:1", "Double Backpack Size", ModUpdateItemKind.Workshop, ModUpdateItemStage.Downloading));
            builder.UpdateStrip.Report(new ModUpdateItemProgress("github:owner/Pack", "Sort To Tabs", ModUpdateItemKind.GitHub, ModUpdateItemStage.Waiting));
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var controls = window.GetVisualDescendants().OfType<Control>().ToList();
            var result = controls
                .Where(control => AutomationProperties.GetAutomationId(control)?.StartsWith("Queue.Update.", StringComparison.Ordinal) == true
                    && AutomationProperties.GetAutomationId(control) != "Queue.Update.Status")
                .ToDictionary(control => AutomationProperties.GetAutomationId(control)!, Texts);
            var queuePart = controls.Single(control => AutomationProperties.GetAutomationId(control) == "Queue.Empty").IsEffectivelyVisible;
            var during = strip.IsEffectivelyVisible;

            builder.UpdateStrip.Clear();
            Dispatcher.UIThread.RunJobs();
            var after = strip.IsEffectivelyVisible;
            window.Close();
            return (before, (result, during), queuePart, after);
        });

        await Assert.That(stripBefore).IsFalse();
        await Assert.That(tiles.during).IsTrue();
        await Assert.That(tiles.result["Queue.Update.workshop:1"]).IsEqualTo("Double Backpack Size | Downloading update");
        await Assert.That(tiles.result["Queue.Update.github:owner/Pack"]).IsEqualTo("Sort To Tabs | Update waiting");
        await Assert.That(queuePartShown).IsFalse().Because("an empty queue isn't shown while only updates run");
        await Assert.That(stripAfter).IsFalse();
    }
}