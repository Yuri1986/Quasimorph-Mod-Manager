using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Queue.Views;
using QMM.App.Shell.Views;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.UI.Queue.WhenShowingQueue;

/// <summary>
/// Spec "Download queue": the download strip shows each entry's title, ID and badge.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldListEveryEntryWithItsBadge
{
    private readonly HeadlessSession _session;

    public ShouldListEveryEntryWithItsBadge(HeadlessSession session)
    {
        _session = session;
    }

    private static QueueEntry Entry(ulong id, string title, string? error = null) =>
        new(new WorkshopModSource(id), title, null, FakeClock.DefaultStart, error);

    private static string Texts(Control control) => string.Join(
        " | ",
        control.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsVisible).Select(text => text.Text).Where(text => !string.IsNullOrEmpty(text)));

    [Test]
    public async Task InTheMainWindow()
    {
        var (rows, emptyHintVisible) = await _session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder();
            builder.LibraryLoader.Snapshot = new LibraryFixture().ExistingInstall();
            builder.Queue.With(Entry(3348894966, "Double Backpack Size"), Entry(3781456854, "Upgradeable Backpacks", "Failure"));
            var viewModel = builder.Build();
            var window = new MainWindow { DataContext = viewModel };
            window.Show();
            await viewModel.Library.RefreshCommand.ExecuteAsync(null);
            await viewModel.Queue.LoadAsync();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var controls = window.GetVisualDescendants().OfType<Control>().ToList();
            var result = controls
                .Where(control => AutomationProperties.GetAutomationId(control)?.StartsWith("Queue.Entry.3", StringComparison.Ordinal) == true)
                .ToDictionary(control => AutomationProperties.GetAutomationId(control)!, Texts);
            var hint = controls.Single(control => AutomationProperties.GetAutomationId(control) == "Queue.Empty").IsVisible;
            window.Close();
            return (result, hint);
        });

        await Assert.That(rows["Queue.Entry.3348894966"]).IsEqualTo("Double Backpack Size | 3348894966 | Installed");
        await Assert.That(rows["Queue.Entry.3781456854"]).IsEqualTo("Upgradeable Backpacks | 3781456854 | Failure | Failed");
        await Assert.That(emptyHintVisible).IsFalse();
    }

    [Test]
    public async Task OrSayThatItIsEmpty()
    {
        var (hintVisible, buttons, stripShown) = await _session.Dispatch(async () =>
        {
            var viewModel = new MainWindowViewModelBuilder().Build();
            await viewModel.Queue.LoadAsync();
            var mainWindow = new MainWindow { DataContext = viewModel };
            mainWindow.Show();
            Dispatcher.UIThread.RunJobs();
            var strip = mainWindow.GetVisualDescendants().OfType<DownloadQueueView>().Single().IsEffectivelyVisible;
            mainWindow.Close();

            // The main window hides the empty strip, so its empty state is checked on the view alone.
            var window = new Window { Content = new DownloadQueueView { DataContext = viewModel.Queue } };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var controls = window.GetVisualDescendants().OfType<Control>().ToList();
            var hint = controls.Single(control => AutomationProperties.GetAutomationId(control) == "Queue.Empty").IsVisible;
            var states = controls.OfType<Button>()
                .Where(button => AutomationProperties.GetAutomationId(button)?.StartsWith("Queue.", StringComparison.Ordinal) == true)
                .ToDictionary(button => AutomationProperties.GetAutomationId(button)!, button => button.IsEffectivelyEnabled);
            window.Close();
            return (hint, states, strip);
        });

        await Assert.That(stripShown).IsFalse();
        await Assert.That(hintVisible).IsTrue();
        await Assert.That(buttons).IsEquivalentTo(new Dictionary<string, bool>
        {
            ["Queue.Clear"] = false,
            ["Queue.Download"] = true,
            ["Queue.Stop"] = false,
        });
    }
}