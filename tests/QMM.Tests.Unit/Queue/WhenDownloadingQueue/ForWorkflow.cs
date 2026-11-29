using NSubstitute;

using QMM.App.Dialogs.Models;
using QMM.App.Operations.Models;
using QMM.App.Queue.Services;
using QMM.Core.Operations.Models;
using QMM.Core.Operations.Services;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Operations.Services;

namespace QMM.Tests.Unit.Queue.WhenDownloadingQueue;

public class ForWorkflow
{
    private readonly ScriptedOperationGuard _guard = new();
    private readonly RecordingDialogService _dialogs = new();
    private readonly IDownloadQueueRunner _runner = Substitute.For<IDownloadQueueRunner>();
    private readonly OperationTracker _tracker = new();
    private readonly DownloadQueueWorkflow _workflow;

    public ForWorkflow()
    {
        _workflow = new DownloadQueueWorkflow(_guard, _tracker, _runner, _dialogs);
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
    public async Task Failures_AreShownInAnError_WithTheWarnings()
    {
        RunReturns(new QueueRunResult(["One"], [new QueueItemFailure("Two", "Failure")], [], ["One needs mods that aren't installed: MCM."]));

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
        RunReturns(new QueueRunResult([], [new QueueItemFailure("Two", "Failure")], [], []));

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
}