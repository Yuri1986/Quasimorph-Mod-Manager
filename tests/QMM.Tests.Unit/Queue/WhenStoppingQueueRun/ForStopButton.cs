using QMM.App.Queue.ViewModels;
using QMM.Core.Queue.Models;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Queue.WhenStoppingQueueRun;

/// <summary>
/// Spec "Download queue", Running: the panel's Stop cancels the run in progress; the run's token belongs to that run.
/// </summary>
public class ForStopButton
{
    private readonly MainWindowViewModelBuilder _builder = new();

    private async Task<DownloadQueueViewModel> LoadedPanel()
    {
        var panel = _builder.Build().Queue;
        await panel.LoadAsync();
        return panel;
    }

    // A disposed token source refuses its wait handle; a live one hands it out.
    private static bool IsDisposed(CancellationToken token)
    {
        try
        {
            _ = token.WaitHandle;
            return false;
        }
        catch (ObjectDisposedException)
        {
            return true;
        }
    }

    // Starts a run that waits until it is released or stopped.
    private async Task<(DownloadQueueViewModel Panel, Task Run, TaskCompletionSource Hold)> RunningPanel()
    {
        var hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _builder.DownloadQueue.Hold = hold;
        var panel = await LoadedPanel();
        var run = panel.DownloadCommand.ExecuteAsync(null);
        return (panel, run, hold);
    }

    [Test]
    public async Task Stop_IsUnavailable_WhenNothingRuns()
    {
        var panel = await LoadedPanel();

        await Assert.That(panel.IsRunning).IsFalse();
        await Assert.That(panel.StopCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task Stop_IsAvailable_WhileTheQueueRuns()
    {
        var (panel, run, hold) = await RunningPanel();

        await Assert.That(panel.IsRunning).IsTrue();
        await Assert.That(panel.StopCommand.CanExecute(null)).IsTrue();

        hold.SetResult();
        await run;
        await Assert.That(panel.IsRunning).IsFalse();
        await Assert.That(panel.StopCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task Stop_IsUnavailable_DuringTheFinalRescan()
    {
        // Once the workflow has returned nothing observes the run's token, so a click could only show "stopping".
        _builder.DownloadQueue.Result = new QueueRunResult(["One"], [], [], []);
        var panel = await LoadedPanel();
        var scansBefore = _builder.LibraryLoader.LoadCount;
        var rescan = _builder.LibraryLoader.HoldNextLoad();

        var run = panel.DownloadCommand.ExecuteAsync(null);

        await Assert.That(_builder.LibraryLoader.LoadCount).IsEqualTo(scansBefore + 1);
        await Assert.That(panel.IsBusy).IsTrue();
        await Assert.That(panel.IsRunning).IsFalse();
        await Assert.That(panel.StopCommand.CanExecute(null)).IsFalse();

        rescan.SetResult();
        await run;
        await Assert.That(panel.Notice).IsEqualTo("Installed 1 mods.");
        await Assert.That(panel.IsBusy).IsFalse();
    }

    [Test]
    public async Task Stop_CancelsTheTokenTheWorkflowReceived()
    {
        var (panel, run, _) = await RunningPanel();
        var token = _builder.DownloadQueue.Tokens.Single();
        await Assert.That(token.CanBeCanceled).IsTrue();
        await Assert.That(token.IsCancellationRequested).IsFalse();

        panel.StopCommand.Execute(null);
        await run;

        await Assert.That(token.IsCancellationRequested).IsTrue();
        await Assert.That(panel.Notice).IsEqualTo(DownloadQueueViewModel.StoppedNotice);
        await Assert.That(panel.IsBusy).IsFalse();
        await Assert.That(panel.Progress).IsNull();
    }

    [Test]
    public async Task Stop_IsDisabled_WhileTheRunIsStopping()
    {
        // The token's callback runs during Stop, while the run hasn't ended yet.
        var (panel, run, _) = await RunningPanel();
        var token = _builder.DownloadQueue.Tokens.Single();
        bool? canStopWhileStopping = null;
        bool? stoppingWhileStopping = null;
        using var registration = token.Register(() =>
        {
            canStopWhileStopping = panel.StopCommand.CanExecute(null);
            stoppingWhileStopping = panel.IsStopping;
        });

        panel.StopCommand.Execute(null);
        await run;

        await Assert.That(canStopWhileStopping).IsFalse();
        await Assert.That(stoppingWhileStopping).IsTrue();
        await Assert.That(panel.IsStopping).IsFalse();
    }

    [Test]
    public async Task AStoppedRun_ScansTheLibrary_ForWhatItInstalledBeforeTheStop()
    {
        var (panel, run, _) = await RunningPanel();
        var scansBefore = _builder.LibraryLoader.LoadCount;

        panel.StopCommand.Execute(null);
        await run;

        await Assert.That(_builder.LibraryLoader.LoadCount).IsEqualTo(scansBefore + 1);
    }

    [Test]
    public async Task TheNextRun_GetsAFreshToken_AndStopIsAvailableAgain()
    {
        var (panel, first, _) = await RunningPanel();
        panel.StopCommand.Execute(null);
        await first;

        var hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _builder.DownloadQueue.Hold = hold;
        _builder.DownloadQueue.Result = new QueueRunResult(["One"], [], [], []);
        var second = panel.DownloadCommand.ExecuteAsync(null);

        var tokens = _builder.DownloadQueue.Tokens;
        await Assert.That(tokens.Count).IsEqualTo(2);
        await Assert.That(tokens[1].IsCancellationRequested).IsFalse();
        await Assert.That(panel.StopCommand.CanExecute(null)).IsTrue();

        hold.SetResult();
        await second;
        await Assert.That(panel.Notice).IsEqualTo("Installed 1 mods.");
    }

    [Test]
    public async Task TheTokenSource_IsDisposed_AfterASuccessfulRun()
    {
        var panel = await LoadedPanel();

        await panel.DownloadCommand.ExecuteAsync(null);

        await Assert.That(IsDisposed(_builder.DownloadQueue.Tokens.Single())).IsTrue();
    }

    [Test]
    public async Task TheTokenSource_IsDisposed_AfterAFailedRun()
    {
        _builder.DownloadQueue.Failure = new InvalidOperationException("The run failed.");
        var panel = await LoadedPanel();

        await Assert.That(() => panel.DownloadCommand.ExecuteAsync(null)).Throws<InvalidOperationException>();

        await Assert.That(IsDisposed(_builder.DownloadQueue.Tokens.Single())).IsTrue();
        await Assert.That(panel.IsRunning).IsFalse();
        await Assert.That(panel.StopCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task ACancelThatIsntTheStop_Propagates_AndIsntReportedAsStopped()
    {
        // Only the panel's own Stop ends a run as stopped; any other OperationCanceledException is an error.
        _builder.DownloadQueue.Failure = new OperationCanceledException();
        var panel = await LoadedPanel();
        var scansBefore = _builder.LibraryLoader.LoadCount;

        await Assert.That(() => panel.DownloadCommand.ExecuteAsync(null)).Throws<OperationCanceledException>();

        await Assert.That(panel.Notice).IsNotEqualTo(DownloadQueueViewModel.StoppedNotice);
        await Assert.That(_builder.LibraryLoader.LoadCount).IsEqualTo(scansBefore);
        await Assert.That(panel.IsRunning).IsFalse();
        await Assert.That(panel.IsBusy).IsFalse();
    }

    [Test]
    public async Task TheTokenSource_IsDisposed_AfterAStoppedRun()
    {
        var (panel, run, _) = await RunningPanel();

        panel.StopCommand.Execute(null);
        await run;

        await Assert.That(IsDisposed(_builder.DownloadQueue.Tokens.Single())).IsTrue();
    }
}