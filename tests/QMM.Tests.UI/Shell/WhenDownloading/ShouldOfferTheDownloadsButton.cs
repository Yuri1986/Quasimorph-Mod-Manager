using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Queue.Views;
using QMM.App.Shell.Views;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Shell.WhenDownloading;

/// <summary>
/// Spec "Main window", status bar: the Downloads button sits next to Log only while mods download, and hides or shows
/// the download strip.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldOfferTheDownloadsButton
{
    private readonly HeadlessSession _session;

    public ShouldOfferTheDownloadsButton(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task ThatHidesAndShowsTheStrip()
    {
        var (buttonBefore, buttonDuring, stripAfterClick, buttonAfter) = await _session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder();
            var viewModel = builder.Build();
            await viewModel.Queue.LoadAsync();
            var window = new MainWindow { DataContext = viewModel };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var button = window.GetVisualDescendants().OfType<Button>()
                .Single(b => AutomationProperties.GetAutomationId(b) == "StatusBar.Downloads");
            var strip = window.GetVisualDescendants().OfType<DownloadQueueView>().Single();
            var before = button.IsEffectivelyVisible;

            builder.UpdateStrip.Report(new ModUpdateItemProgress("workshop:1", "Mod", ModUpdateItemKind.Workshop, ModUpdateItemStage.Downloading));
            Dispatcher.UIThread.RunJobs();
            var during = (button.IsEffectivelyVisible, strip.IsEffectivelyVisible, button.Classes.Contains("open"));
            button.Command!.Execute(null);
            Dispatcher.UIThread.RunJobs();
            var afterClick = (strip.IsEffectivelyVisible, button.Classes.Contains("open"));

            builder.UpdateStrip.Clear();
            Dispatcher.UIThread.RunJobs();
            var after = button.IsEffectivelyVisible;
            window.Close();
            return (before, during, afterClick, after);
        });

        await Assert.That(buttonBefore).IsFalse();
        await Assert.That(buttonDuring).IsEqualTo((true, true, true));
        await Assert.That(stripAfterClick).IsEqualTo((false, false));
        await Assert.That(buttonAfter).IsFalse();
    }
}