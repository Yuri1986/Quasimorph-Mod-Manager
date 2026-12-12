using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.Import.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Queue.Services;
using QMM.App.Threading.Services;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Models;
using QMM.Core.Operations.Services;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Exceptions;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Operations.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.Threading.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Queue.WhenDownloadingQueue;

public class ForWorkflow
{
    private readonly ScriptedOperationGuard _guard = new();
    private readonly RecordingDialogService _dialogs = new();
    private readonly IDownloadQueueRunner _runner = Substitute.For<IDownloadQueueRunner>();
    private readonly IGitHubQueueRunner _gitHubRunner = Substitute.For<IGitHubQueueRunner>();
    private readonly FakeDownloadQueue _queue = new();
    private readonly ITrustNotice _trustNotice = Substitute.For<ITrustNotice>();
    private readonly OperationTracker _tracker = new();
    private readonly QueueActivity _activity = new();
    private readonly FakeTimeProvider _time = new();
    private readonly DownloadQueueWorkflow _workflow;

    public ForWorkflow()
    {
        _workflow = new DownloadQueueWorkflow(_guard, _tracker, _runner, _gitHubRunner, _queue, _trustNotice, new BatchResultReporter(_dialogs), _activity, new ElapsedProgressFactory(_time), NullLogger<DownloadQueueWorkflow>.Instance);
        _trustNotice.AcknowledgeAsync(Arg.Any<CancellationToken>()).Returns(true);
        _gitHubRunner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns(QueueRunResult.Empty);
    }

    private void RunReturns(QueueRunResult result) =>
        _runner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns(result);

    [Test]
    public async Task AcceptanceTestFour_TheGuardChecksDownloadQueue_AndARefusalRunsNothing()
    {
        _guard.Decision = GuardDecision.Refused;

        var result = await _workflow.RunAsync();

        await Assert.That(result).IsNull();
        await Assert.That(_guard.Requests).IsEquivalentTo([Operation.DownloadQueue]);
        await _runner.DidNotReceiveWithAnyArgs().RunAsync(default, default);
    }

    [Test]
    public async Task ACleanRun_ShowsNoDialog_AndIsTrackedWhileItRuns()
    {
        var busy = false;
        _runner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            busy = _tracker.IsBusy;
            return new QueueRunResult(["Double Backpack Size"], [], [], []);
        });

        var result = await _workflow.RunAsync();

        await Assert.That(result!.Installed.Count).IsEqualTo(1);
        await Assert.That(busy).IsTrue();
        await Assert.That(_tracker.IsBusy).IsFalse();
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task EveryEntryOfTheRun_IsWaitingWhileItRuns_AndForgottenAfterwards()
    {
        _queue.With(WorkshopEntry(), GitHubEntry());
        var during = new List<QueueEntryActivity?>();
        _runner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            during.Add(_activity.Of(WorkshopEntry().Key));
            during.Add(_activity.Of(GitHubEntry().Key));
            return QueueRunResult.Empty;
        });

        _ = await _workflow.RunAsync();

        await Assert.That(during).IsEquivalentTo(new QueueEntryActivity?[] { QueueEntryActivity.Waiting, QueueEntryActivity.Waiting });
        await Assert.That(_activity.Of(WorkshopEntry().Key)).IsNull();
        await Assert.That(_activity.Of(GitHubEntry().Key)).IsNull();
    }

    [Test]
    public async Task ARunThatThrows_StillForgetsTheActivity()
    {
        _queue.With(WorkshopEntry());
        _runner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns<QueueRunResult>(_ => throw new OperationCanceledException());

        await Assert.That(() => _workflow.RunAsync()).Throws<OperationCanceledException>();

        await Assert.That(_activity.Of(WorkshopEntry().Key)).IsNull();
    }

    [Test]
    public async Task EachStep_CarriesTheTimeSinceTheRunStarted()
    {
        _queue.With(WorkshopEntry());
        _runner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var progress = call.Arg<IProgress<string>?>()!;
            progress.Report("Starting SteamCMD");
            _time.Advance(TimeSpan.FromSeconds(42));
            return QueueRunResult.Empty;
        });
        var steps = new List<string>();

        _ = await _workflow.RunAsync(new SynchronousProgress<string>(steps.Add));

        await Assert.That(steps[0]).IsEqualTo("Starting SteamCMD · 0:00");
        await Assert.That(steps[^1]).IsEqualTo("Starting SteamCMD · 0:42");
    }

    [Test]
    public async Task Failures_AreShownInAnError_WithTheWarnings()
    {
        RunReturns(new QueueRunResult(["One"], [new InstallFailure("Two", "Failure")], [], ["One needs mods that aren't installed: MCM."]));

        _ = await _workflow.RunAsync();

        var dialog = _dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo(DownloadQueueWorkflow.SummaryTitle);
        await Assert.That(dialog.Message).Contains("Installed 1 of 2 mods");
        await Assert.That(dialog.Message).Contains("Two: Failure");
        await Assert.That(dialog.Message).Contains("MCM");
    }

    [Test]
    public async Task OnlyFailures_UseTheFailedTitle()
    {
        RunReturns(new QueueRunResult([], [new InstallFailure("Two", "Failure")], [], []));

        _ = await _workflow.RunAsync();

        await Assert.That(_dialogs.Shown.Single().Title).IsEqualTo(DownloadQueueWorkflow.FailedTitle);
    }

    [Test]
    public async Task WarningsAlone_AreAMessage()
    {
        RunReturns(new QueueRunResult(["One"], [], [], ["One isn't in the game's load order."]));

        _ = await _workflow.RunAsync();

        var dialog = _dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(dialog.Message).IsEqualTo("One isn't in the game's load order.");
    }

    [Test]
    public async Task ACancelledRun_ShowsTheWarningsOfWhatItInstalled_ThenThrows_AndSkipsGitHub()
    {
        // CS-A3: the summary of the items installed before the cancel isn't lost, and the caller still sees the cancel.
        _queue.With(WorkshopEntry(), GitHubEntry());
        using var cancellation = new CancellationTokenSource();
        CancelRunWith(cancellation, new QueueRunResult(["One"], [], [], ["One needs mods that aren't installed: MCM."]));

        var thrown = await Assert.That(() => _workflow.RunAsync(null, cancellation.Token)).Throws<OperationCanceledException>();

        await Assert.That(thrown).IsTypeOf<QueueRunCancelledException>();

        var dialog = _dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(dialog.Title).IsEqualTo(DownloadQueueWorkflow.StoppedTitle);
        await Assert.That(dialog.Message).Contains("MCM");
        await _gitHubRunner.DidNotReceiveWithAnyArgs().RunAsync(default, default);
    }

    [Test]
    public async Task ACancelDuringTheGitHubEntries_StillShowsTheWorkshopWarnings_ThenThrows()
    {
        _queue.With(WorkshopEntry(), GitHubEntry());
        using var cancellation = new CancellationTokenSource();
        RunReturns(new QueueRunResult(["One"], [new InstallFailure("Two", "Failure")], [], ["One isn't in the game's load order."]));
        _gitHubRunner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns<QueueRunResult>(_ =>
        {
            cancellation.Cancel();
            throw new OperationCanceledException(cancellation.Token);
        });

        await Assert.That(() => _workflow.RunAsync(null, cancellation.Token)).Throws<OperationCanceledException>();

        var dialog = _dialogs.Shown.Single();
        await Assert.That(dialog.Title).IsEqualTo(DownloadQueueWorkflow.StoppedTitle);
        await Assert.That(dialog.Message).Contains("Two: Failure");
        await Assert.That(dialog.Message).Contains("load order");
    }

    [Test]
    public async Task ACancelledRunThatDidNothing_ShowsNoDialog()
    {
        using var cancellation = new CancellationTokenSource();
        CancelRunWith(cancellation, QueueRunResult.Empty);

        await Assert.That(() => _workflow.RunAsync(null, cancellation.Token)).Throws<OperationCanceledException>();

        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task ACancelledRunWithOnlyFailures_IsTitledStopped_NotFailed()
    {
        // CS-A3: nothing installed before the cancel is still a stopped run, not a failed one.
        _queue.With(WorkshopEntry());
        using var cancellation = new CancellationTokenSource();
        CancelRunWith(cancellation, new QueueRunResult([], [new InstallFailure("One", "Failure")], [], []));

        await Assert.That(() => _workflow.RunAsync(null, cancellation.Token)).Throws<OperationCanceledException>();

        var dialog = _dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo(DownloadQueueWorkflow.StoppedTitle);
        await Assert.That(dialog.Message).Contains("One: Failure");
    }

    private void CancelRunWith(CancellationTokenSource cancellation, QueueRunResult partial) =>
        _runner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns<QueueRunResult>(_ =>
        {
            cancellation.Cancel();
            throw new QueueRunCancelledException(partial, new OperationCanceledException(cancellation.Token));
        });

    private static QueueEntry GitHubEntry() => new(
        new GitHubModSource("o", "r", "r-*.zip", "v1", FakeClock.DefaultStart, false),
        "r",
        FakeClock.DefaultStart,
        FakeClock.DefaultStart);

    private static QueueEntry WorkshopEntry() => new(new WorkshopModSource(1), "One", null, FakeClock.DefaultStart);

    [Test]
    public async Task WithoutGitHubEntries_TheTrustNoticeIsntShown_AndTheGitHubRunnerDoesntRun()
    {
        _queue.With(WorkshopEntry());
        RunReturns(QueueRunResult.Empty);

        _ = await _workflow.RunAsync();

        await _trustNotice.DidNotReceiveWithAnyArgs().AcknowledgeAsync(default);
        await _gitHubRunner.DidNotReceiveWithAnyArgs().RunAsync(default, default);
    }

    [Test]
    public async Task AMixedQueue_RunsWorkshopThenGitHub_AndCombinesTheResults()
    {
        _queue.With(WorkshopEntry(), GitHubEntry());
        RunReturns(new QueueRunResult(["One"], [], [], []));
        _gitHubRunner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns(new QueueRunResult(["SortToTabs"], [new InstallFailure("r2", "Failure")], [], []));

        var result = await _workflow.RunAsync();

        await Assert.That(_guard.Requests).IsEquivalentTo([Operation.DownloadQueue]);
        await Assert.That(result!.Installed).IsEquivalentTo(["One", "SortToTabs"]);
        await Assert.That(_dialogs.Shown.Single().Message).Contains("Installed 2 of 3 mods");
    }

    [Test]
    public async Task AGitHubOnlyQueue_NeedsOnlyTheInstallSettings_AndSkipsTheWorkshopRunner()
    {
        _queue.With(GitHubEntry());

        _ = await _workflow.RunAsync();

        await Assert.That(_guard.Requests).IsEquivalentTo([Operation.Install]);
        await _runner.DidNotReceiveWithAnyArgs().RunAsync(default, default);
        await _gitHubRunner.ReceivedWithAnyArgs(1).RunAsync(default, default);
    }

    [Test]
    public async Task ACancelledTrustNotice_LeavesTheGitHubEntriesQueued()
    {
        _queue.With(GitHubEntry());
        _trustNotice.AcknowledgeAsync(Arg.Any<CancellationToken>()).Returns(false);

        var result = await _workflow.RunAsync();

        await _gitHubRunner.DidNotReceiveWithAnyArgs().RunAsync(default, default);
        await Assert.That(_queue.Entries.Count).IsEqualTo(1);

        // Nothing ran, so there is no result to report: the queue doesn't say it had nothing to download.
        await Assert.That(result).IsNull();
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task ACancelledTrustNotice_InAMixedQueue_StillRunsTheWorkshopEntries()
    {
        _queue.With(WorkshopEntry(), GitHubEntry());
        _trustNotice.AcknowledgeAsync(Arg.Any<CancellationToken>()).Returns(false);
        RunReturns(new QueueRunResult(["One"], [], [], []));

        var result = await _workflow.RunAsync();

        await Assert.That(result!.Installed).IsEquivalentTo(["One"]);
        await _gitHubRunner.DidNotReceiveWithAnyArgs().RunAsync(default, default);
    }

    [Test]
    public async Task TheTrustNotice_IsAskedBeforeTheRunIsTracked()
    {
        _queue.With(WorkshopEntry(), GitHubEntry());
        RunReturns(QueueRunResult.Empty);
        var busyAtNotice = true;
        _trustNotice.AcknowledgeAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            busyAtNotice = _tracker.IsBusy;
            return true;
        });

        _ = await _workflow.RunAsync();

        await Assert.That(busyAtNotice).IsFalse();
        await _gitHubRunner.ReceivedWithAnyArgs(1).RunAsync(default, default);
    }
}