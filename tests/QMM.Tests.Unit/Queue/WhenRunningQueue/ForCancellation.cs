using Microsoft.Extensions.Logging;

using NSubstitute;

using QMM.Core.Queue.Exceptions;
using QMM.Core.SteamCmd.Models;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Queue.WhenRunningQueue;

/// <summary>
/// CS-A3: a run cancelled part-way throws, and the exception carries what it did, so the warnings of the mods it installed aren't lost.
/// </summary>
public class ForCancellation : QueueRunnerTestBase
{
    [Test]
    public async Task ACancelDuringTheSecondInstall_ThrowsWithTheFirstItemsResult()
    {
        Publish(1000001, "One", "One", null, "Crynano_ModConfigMenu");
        Publish(1000002, "Two", "Two");
        Queue.With(Entry(1000001), Entry(1000002));
        using var cancellation = new CancellationTokenSource();
        var progress = new SynchronousProgress<string>(report =>
        {
            if (report == "Installing Two")
            {
                cancellation.Cancel();
            }
        });

        var exception = await Assert.That(() => Runner.RunAsync(progress, cancellation.Token)).Throws<QueueRunCancelledException>();

        var result = exception!.Result;
        await Assert.That(exception.CancellationToken).IsEqualTo(cancellation.Token);
        await Assert.That(exception.InnerException).IsTypeOf<OperationCanceledException>();
        await Assert.That(result.Installed).IsEquivalentTo(["One"]);
        await Assert.That(result.Warnings.Any(warning => warning.Contains("Crynano_ModConfigMenu", StringComparison.Ordinal))).IsTrue();
        await Assert.That(Queue.Entries.Select(entry => entry.WorkshopId)).IsEquivalentTo([(ulong?)1000002]);
        await Assert.That(Queue.Entries.Single().Error).IsNull();
    }

    [Test]
    public async Task ACancel_IsntLoggedAsTheUsersStop_WhichTheWorkflowLogs()
    {
        // The download queue workflow logs the stop of the whole run once; the runner only notes where it landed.
        Publish(1000001, "One", "One");
        Queue.With(Entry(1000001));
        using var cancellation = new CancellationTokenSource();
        var progress = new SynchronousProgress<string>(_ => cancellation.Cancel());

        await Assert.That(() => Runner.RunAsync(progress, cancellation.Token)).Throws<QueueRunCancelledException>();

        await Assert.That(RunnerLog.Collector.GetSnapshot().Where(record => record.Level >= LogLevel.Information)).IsEmpty();
    }

    [Test]
    public async Task ARunThatEnds_ReturnsItsResult()
    {
        Publish(1000001, "One", "One");
        Queue.With(Entry(1000001));

        var result = await Runner.RunAsync();

        await Assert.That(result.Installed).IsEquivalentTo(["One"]);
    }

    [Test]
    public async Task ACancelOfAnotherToken_StillThrows()
    {
        // Only the caller's own cancellation is a cancelled run; any other OperationCanceledException is an error.
        Publish(1000001, "One", "One");
        Queue.With(Entry(1000001));
        SteamCmd.DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns<Task<SteamCmdDownloadResult>>(_ => throw new OperationCanceledException());

        var exception = await Assert.That(() => Runner.RunAsync()).Throws<OperationCanceledException>();

        await Assert.That(exception).IsNotTypeOf<QueueRunCancelledException>();
    }
}