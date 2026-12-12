using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using QMM.App.Dialogs.Services;
using QMM.App.Import.Abstractions;
using QMM.App.Queue.Services;
using QMM.App.Threading.Services;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Services;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Exceptions;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Operations.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Queue.WhenStoppingQueueRun;

/// <summary>
/// Stopping a queue run is a user-visible action: wherever the stop lands, the workflow logs it once at Information.
/// </summary>
public class ShouldLogTheStopOnce
{
    private readonly IDownloadQueueRunner _runner = Substitute.For<IDownloadQueueRunner>();
    private readonly IGitHubQueueRunner _gitHubRunner = Substitute.For<IGitHubQueueRunner>();
    private readonly FakeDownloadQueue _queue = new();
    private readonly ITrustNotice _trustNotice = Substitute.For<ITrustNotice>();
    private readonly FakeLogger<DownloadQueueWorkflow> _log = new();
    private readonly CancellationTokenSource _cancellation = new();
    private readonly DownloadQueueWorkflow _workflow;

    public ShouldLogTheStopOnce()
    {
        _workflow = new DownloadQueueWorkflow(
            new ScriptedOperationGuard(),
            new OperationTracker(),
            _runner,
            _gitHubRunner,
            _queue,
            _trustNotice,
            new BatchResultReporter(new RecordingDialogService()),
            new QueueActivity(),
            new ElapsedProgressFactory(new FakeTimeProvider()),
            _log);
        _trustNotice.AcknowledgeAsync(Arg.Any<CancellationToken>()).Returns(true);
        _runner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns(QueueRunResult.Empty);
        _gitHubRunner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns(QueueRunResult.Empty);
        _queue.With(WorkshopEntry(), GitHubEntry());
    }

    [After(Test)]
    public void DisposeCancellation() => _cancellation.Dispose();

    [Test]
    public async Task WhenTheStopLandsInTheWorkshopEntries()
    {
        _runner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns<QueueRunResult>(_ =>
        {
            _cancellation.Cancel();
            throw new QueueRunCancelledException(new QueueRunResult(["One"], [], [], []), new OperationCanceledException(_cancellation.Token));
        });

        await Assert.That(() => _workflow.RunAsync(null, _cancellation.Token)).Throws<OperationCanceledException>();

        await AssertOneStopEntry();
    }

    [Test]
    public async Task WhenTheStopLandsInTheGitHubEntries()
    {
        _gitHubRunner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns<QueueRunResult>(_ =>
        {
            _cancellation.Cancel();
            throw new OperationCanceledException(_cancellation.Token);
        });

        await Assert.That(() => _workflow.RunAsync(null, _cancellation.Token)).Throws<OperationCanceledException>();

        await AssertOneStopEntry();
    }

    [Test]
    public async Task WhenTheStopLandsBeforeEitherRunnerStarts()
    {
        _trustNotice.AcknowledgeAsync(Arg.Any<CancellationToken>()).Returns<bool>(_ =>
        {
            _cancellation.Cancel();
            throw new OperationCanceledException(_cancellation.Token);
        });

        await Assert.That(() => _workflow.RunAsync(null, _cancellation.Token)).Throws<OperationCanceledException>();

        await _runner.DidNotReceiveWithAnyArgs().RunAsync(default, default);
        await AssertOneStopEntry();
    }

    [Test]
    public async Task NotForACancelThatIsntTheStop()
    {
        _runner.RunAsync(Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns<QueueRunResult>(_ => throw new OperationCanceledException());

        await Assert.That(() => _workflow.RunAsync(null, _cancellation.Token)).Throws<OperationCanceledException>();

        await Assert.That(_log.Collector.GetSnapshot().Where(record => record.Level == LogLevel.Information)).IsEmpty();
    }

    private async Task AssertOneStopEntry()
    {
        var entries = _log.Collector.GetSnapshot().Where(record => record.Level == LogLevel.Information).ToList();
        await Assert.That(entries.Count).IsEqualTo(1);
        await Assert.That(entries[0].Message).Contains("Stopped the download queue");
    }

    private static QueueEntry GitHubEntry() => new(
        new GitHubModSource("o", "r", "r-*.zip", "v1", FakeClock.DefaultStart, false),
        "r",
        FakeClock.DefaultStart,
        FakeClock.DefaultStart);

    private static QueueEntry WorkshopEntry() => new(new WorkshopModSource(1), "One", null, FakeClock.DefaultStart);
}