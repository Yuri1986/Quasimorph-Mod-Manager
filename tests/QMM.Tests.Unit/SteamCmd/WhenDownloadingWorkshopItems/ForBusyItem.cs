using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Models;
using QMM.Tests.Unit.Support.Time.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenDownloadingWorkshopItems;

/// <summary>
/// Steam answers "Busy" for a while: after the usual second run, the busy items are downloaded again after a pause, up
/// to the configured number of times.
/// </summary>
public sealed class ForBusyItem : SteamCmdTestBase
{
    private const ulong Item = 1_000_000_001;
    private const ulong Other = 1_000_000_002;
    private const ulong Third = 1_000_000_003;

    private static string Success(ulong id) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"Downloading item {id} ...Success. Downloaded item {id} to \"{{folder}}/steamapps/workshop/content/2059170/{id}\" (10 bytes)");

    private static string Failure(ulong id, string reason) =>
        string.Create(CultureInfo.InvariantCulture, $"Downloading item {id} ...ERROR! Download item {id} failed ({reason}).");

    private static string Busy(ulong id) => Failure(id, "Busy");

    private List<ulong> ItemsOf(int request) =>
        [.. Runner.Requests[request].Arguments
            .Select((argument, index) => (argument, index))
            .Where(pair => pair.index > 0 && Runner.Requests[request].Arguments[pair.index - 1] == "2059170")
            .Select(pair => ulong.Parse(pair.argument, CultureInfo.InvariantCulture))];

    private void SetRetries(int retries) =>
        Settings.CurrentValue = new QmmSettings { SteamCmdFolder = Folder, SteamCmdBusyRetries = retries };

    private Task<SteamCmdDownloadResult> DownloadAsync(
        IEnumerable<ulong> ids,
        IProgress<string>? progress = null) =>
        Time.AdvanceTimersUntilDoneAsync(CreateClient().DownloadAsync(ids, progress, CancellationToken.None));

    [Test]
    public async Task BusyThenSuccess_WithTheDefault_DownloadsItAfterThePause()
    {
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Success(Item));

        var result = await DownloadAsync([Item]);

        await Assert.That(Runner.Requests.Count).IsEqualTo(3);
        await Assert.That(ItemsOf(2)).IsEquivalentTo([Item]);
        await Assert.That(result.Items.Single().IsSuccess).IsTrue();
        await Assert.That(Time.DueTimes).IsEquivalentTo([Options.BusyRetryDelay]);
    }

    [Test]
    public async Task BusyAnsweredByTheUsualSecondRun_NeedsNoPause()
    {
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Success(Item));

        var result = await DownloadAsync([Item]);

        await Assert.That(Runner.Requests.Count).IsEqualTo(2);
        await Assert.That(result.Items.Single().IsSuccess).IsTrue();
        await Assert.That(Time.DueTimes).IsEmpty();
    }

    [Test]
    public async Task BusyEveryTime_WithOneRetry_FailsWithBusy()
    {
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Busy(Item));

        var result = await DownloadAsync([Item]);

        await Assert.That(Runner.Requests.Count).IsEqualTo(3);
        await Assert.That(result.Items.Single().Error).IsEqualTo("SteamCMD: download failed (Busy)");
        await Assert.That(result.Problem).IsNull();
    }

    [Test]
    public async Task NoRetries_TurnsTheBusyRetryOff()
    {
        SetRetries(0);
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Busy(Item));

        var result = await DownloadAsync([Item]);

        await Assert.That(Runner.Requests.Count).IsEqualTo(2);
        await Assert.That(result.Items.Single().Error).IsEqualTo("SteamCMD: download failed (Busy)");
        await Assert.That(Time.DueTimes).IsEmpty();
    }

    [Test]
    public async Task TwoRetries_SucceedOnTheSecondRetry_AfterTwoPauses()
    {
        SetRetries(2);
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Success(Item));

        var result = await DownloadAsync([Item]);

        await Assert.That(Runner.Requests.Count).IsEqualTo(4);
        await Assert.That(result.Items.Single().IsSuccess).IsTrue();
        await Assert.That(Time.DueTimes).IsEquivalentTo([Options.BusyRetryDelay, Options.BusyRetryDelay]);
    }

    [Test]
    public async Task AnInvalidValue_IsKeptInRange()
    {
        SetRetries(100);
        for (var run = 0; run < 7; run++)
        {
            EnqueueRun(0, Busy(Item));
        }

        var result = await DownloadAsync([Item]);

        await Assert.That(Runner.Requests.Count).IsEqualTo(7);
        await Assert.That(result.Items.Single().IsBusy).IsTrue();
    }

    [Test]
    [Arguments("Failure")]
    [Arguments("File Not Found")]
    public async Task AnotherFailure_IsNotRetriedByTheBusyRule(string reason)
    {
        EnqueueRun(0, Failure(Item, reason));
        EnqueueRun(0, Failure(Item, reason));

        var result = await DownloadAsync([Item]);

        await Assert.That(Runner.Requests.Count).IsEqualTo(2);
        await Assert.That(result.Items.Single().Error).IsEqualTo($"SteamCMD: download failed ({reason})");
        await Assert.That(Time.DueTimes).IsEmpty();
    }

    [Test]
    public async Task OnlyTheBusyItemsAreDownloadedAgain()
    {
        EnqueueRun(0, Success(Item), Failure(Other, "File Not Found"), Busy(Third));
        EnqueueRun(0, Failure(Other, "File Not Found"), Busy(Third));
        EnqueueRun(0, Success(Third));

        var result = await DownloadAsync([Item, Other, Third]);

        await Assert.That(Runner.Requests.Count).IsEqualTo(3);
        await Assert.That(ItemsOf(1)).IsEquivalentTo([Other, Third]);
        await Assert.That(ItemsOf(2)).IsEquivalentTo([Third]);
        await Assert.That(result.Items.Where(item => !item.IsSuccess).Select(item => item.Id)).IsEquivalentTo([Other]);
    }

    [Test]
    public async Task TheRetryWaitsForThePause_WithoutRealTimePassing()
    {
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Success(Item));
        var download = CreateClient().DownloadAsync([Item], null, CancellationToken.None);

        await Time.WaitForTimerAsync();

        await Assert.That(Runner.Requests.Count).IsEqualTo(2);
        await Assert.That(download.IsCompleted).IsFalse();
        await Assert.That(Time.DueTimes).IsEquivalentTo([TimeSpan.FromSeconds(15)]);
        Time.Advance(Options.BusyRetryDelay);
        var result = await download.WaitAsync(RecordingTimeProvider.FailAfter);
        await Assert.That(result.Items.Single().IsSuccess).IsTrue();
    }

    [Test]
    public async Task CancellingDuringThePause_StopsAtOnce()
    {
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Busy(Item));
        using var cancellation = new CancellationTokenSource();
        var download = CreateClient().DownloadAsync([Item], null, cancellation.Token);
        await Time.WaitForTimerAsync();

        await cancellation.CancelAsync();

        await Assert.That(() => download.WaitAsync(RecordingTimeProvider.FailAfter)).Throws<OperationCanceledException>();
        await Assert.That(Runner.Requests.Count).IsEqualTo(2);
    }

    [Test]
    public async Task CancellingDuringTheRetryRun_StopsAtOnce()
    {
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Busy(Item));
        Runner.EnqueueUntilCancelled(out var retryStarted);
        using var cancellation = new CancellationTokenSource();
        var download = CreateClient().DownloadAsync([Item], null, cancellation.Token);
        await Time.WaitForTimerAsync();
        Time.Advance(Options.BusyRetryDelay);
        await retryStarted.WaitAsync(RecordingTimeProvider.FailAfter);
        await Assert.That(download.IsCompleted).IsFalse().Because("the retry run is still running");

        await cancellation.CancelAsync();

        await Assert.That(() => download.WaitAsync(RecordingTimeProvider.FailAfter)).Throws<OperationCanceledException>();
        await Assert.That(Runner.Requests.Count).IsEqualTo(3);
        await Assert.That(Time.DueTimes).IsEquivalentTo([Options.BusyRetryDelay]);
    }

    [Test]
    [Arguments(-1)]
    [Arguments(-15_000)]
    public async Task ANegativePause_CountsAsNone(int milliseconds)
    {
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Busy(Item));
        EnqueueRun(0, Success(Item));
        var options = Options with { BusyRetryDelay = TimeSpan.FromMilliseconds(milliseconds) };

        // The fakes are synchronous and a zero pause needs no timer, so the download has ended when the call returns.
        var download = CreateClient(options).DownloadAsync([Item], null, CancellationToken.None);

        await Assert.That(download.IsCompleted).IsTrue();
        var result = await download;
        await Assert.That(result.Items.Single().IsSuccess).IsTrue();
        await Assert.That(Runner.Requests.Count).IsEqualTo(3);
        await Assert.That(Time.DueTimes).IsEmpty();
    }

    [Test]
    public async Task EachRetry_IsLoggedAndShownInTheProgress()
    {
        SetRetries(2);
        EnqueueRun(0, Busy(Item), Busy(Other));
        EnqueueRun(0, Busy(Item), Busy(Other));
        EnqueueRun(0, Busy(Item), Success(Other));
        EnqueueRun(0, Success(Item));
        var reports = new List<string>();

        _ = await DownloadAsync([Item, Other], new SynchronousProgress(reports.Add));

        var retries = ClientLogger.Collector.GetSnapshot()
            .Where(entry => entry.Message.StartsWith("Steam was busy", StringComparison.Ordinal))
            .ToList();
        await Assert.That(retries.Select(entry => entry.Level)).IsEquivalentTo([LogLevel.Information, LogLevel.Information]);
        await Assert.That(retries.Select(entry => entry.Message)).IsEquivalentTo(
            [
                "Steam was busy with Workshop item(s) 1000000001, 1000000002; trying again in 15 s (attempt 1 of 2)",
                "Steam was busy with Workshop item(s) 1000000001; trying again in 15 s (attempt 2 of 2)",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        // The runs' own stages (Starting SteamCMD, SteamCMD is downloading ...) come in between.
        await Assert.That(reports.Where(report => report.Contains("attempt", StringComparison.Ordinal))).IsEquivalentTo(
            [
                "Steam is busy; trying again in 15 s (attempt 1 of 2)",
                "Downloading 2 Workshop item(s) again with SteamCMD (attempt 1 of 2)",
                "Steam is busy; trying again in 15 s (attempt 2 of 2)",
                "Downloading 1 Workshop item(s) again with SteamCMD (attempt 2 of 2)",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    private sealed class SynchronousProgress : IProgress<string>
    {
        private readonly Action<string> _report;

        public SynchronousProgress(Action<string> report)
        {
            _report = report;
        }

        public void Report(string value) => _report(value);
    }
}