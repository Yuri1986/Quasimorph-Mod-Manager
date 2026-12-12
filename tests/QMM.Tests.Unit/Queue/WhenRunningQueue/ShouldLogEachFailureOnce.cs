using Microsoft.Extensions.Logging;

using QMM.Core.Library.Models;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.Queue.WhenRunningQueue;

/// <summary>
/// CS-D4: a failure is logged once, as a warning, where it is handled. The runner logs the items it fails itself
/// (before SteamCMD); a failed download or install was already logged by the Workshop items installer, so the runner
/// adds only a Debug entry.
/// </summary>
public class ShouldLogEachFailureOnce : QueueRunnerTestBase
{
    [Test]
    public async Task AFailedDownload_IsOnlyADebugEntryOfTheRunner()
    {
        SetLookup(new WorkshopItemLookup(
            1000002, WorkshopItemStatus.Ok, new WorkshopItemDetails(1000002, "Two", Updated), 2059170));
        Queue.With(Entry(1000002));

        _ = await Runner.RunAsync();

        var records = RunnerLog.Collector.GetSnapshot();
        await Assert.That(records.Any(record => record.Level >= LogLevel.Warning)).IsFalse();
        await Assert.That(records.Single(record => record.Level == LogLevel.Debug).Message).Contains("Download item 1000002 failed");
    }

    [Test]
    public async Task AnItemTheRunnerFailsItself_IsAWarning()
    {
        Queue.With(Entry(1000001, "Gone"));

        _ = await Runner.RunAsync();

        var warning = RunnerLog.Collector.GetSnapshot().Single(record => record.Level >= LogLevel.Warning);
        await Assert.That(warning.Message).Contains(WorkshopItemLookup.UnavailableReason);
    }
}