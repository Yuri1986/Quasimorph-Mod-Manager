using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Queue.ViewModels;
using QMM.App.Queue.Views;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.UI.Queue.WhenRunningQueue;

/// <summary>
/// Spec "Download queue": while "Download and install" runs, both views of the queue panel (the main window's strip
/// and the Workshop browser's docked queue) show Stop, bound to the panel's Stop command; it is hidden when nothing runs.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldOfferStop
{
    private readonly HeadlessSession _session;

    public ShouldOfferStop(HeadlessSession session)
    {
        _session = session;
    }

    private sealed record StopState(bool Visible, bool Enabled, bool Bound);

    private static Button StopButton(Window window) => window.GetVisualDescendants()
        .OfType<Button>()
        .Single(button => AutomationProperties.GetAutomationId(button) == "Queue.Stop");

    private static StopState State(Window window, DownloadQueueViewModel viewModel)
    {
        var button = StopButton(window);
        return new StopState(button.IsEffectivelyVisible, button.IsEffectivelyEnabled, ReferenceEquals(button.Command, viewModel.StopCommand));
    }

    private async Task<(StopState Idle, StopState Running, StopState Stopped, bool Cancelled)> RunAndStop(Func<Control> createView)
    {
        return await _session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder();
            builder.Queue.With(new QueueEntry(new WorkshopModSource(3348894966), "Double Backpack Size", null, FakeClock.DefaultStart, null));
            var hold = new TaskCompletionSource();
            builder.DownloadQueue.Hold = hold;
            var viewModel = builder.Build().Queue;
            await viewModel.LoadAsync();
            var view = createView();
            view.DataContext = viewModel;
            var window = new Window { Width = 900, Height = 600, Content = view };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var idle = State(window, viewModel);

            var run = viewModel.DownloadCommand.ExecuteAsync(null);
            Dispatcher.UIThread.RunJobs();
            var running = State(window, viewModel);

            var stop = StopButton(window);
            var centre = stop.TranslatePoint(new Point(stop.Bounds.Width / 2, stop.Bounds.Height / 2), window)!.Value;
            window.MouseDown(centre, MouseButton.Left);
            window.MouseUp(centre, MouseButton.Left);

            // A click that missed would leave the run waiting; fail instead of hanging.
            await run.WaitAsync(TimeSpan.FromSeconds(30));
            Dispatcher.UIThread.RunJobs();
            var stopped = State(window, viewModel);
            var cancelled = builder.DownloadQueue.Tokens.Single().IsCancellationRequested;
            window.Close();
            return (idle, running, stopped, cancelled);
        });
    }

    [Test]
    public async Task InTheDownloadStrip()
    {
        var (idle, running, stopped, cancelled) = await RunAndStop(() => new DownloadQueueView());

        await Assert.That(idle).IsEqualTo(new StopState(false, false, true));
        await Assert.That(running).IsEqualTo(new StopState(true, true, true));
        await Assert.That(stopped).IsEqualTo(new StopState(false, false, true));
        await Assert.That(cancelled).IsTrue();
    }

    [Test]
    public async Task InTheWorkshopBrowsersQueue()
    {
        var (idle, running, stopped, cancelled) = await RunAndStop(() => new DownloadQueueSideView());

        await Assert.That(idle).IsEqualTo(new StopState(false, false, true));
        await Assert.That(running).IsEqualTo(new StopState(true, true, true));
        await Assert.That(stopped).IsEqualTo(new StopState(false, false, true));
        await Assert.That(cancelled).IsTrue();
    }
}