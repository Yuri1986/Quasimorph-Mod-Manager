using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;
using QMM.Tests.Common.Threading.Services;

using static QMM.Tests.Unit.SteamCmd.SteamCmdOutputSamples;

namespace QMM.Tests.Unit.SteamCmd.WhenDownloadingWorkshopItems;

/// <summary>
/// Issue #37: many items are downloaded in several SteamCMD runs.
/// </summary>
public sealed class ForManyItems : SteamCmdTestBase
{
    private static readonly SteamCmdOptions SmallRuns = new() { MaxItemsPerRun = 3 };

    private static ulong[] Ids(int count) => [.. Enumerable.Range(1, count).Select(i => 1_000_000_000UL + (ulong)i)];

    [Test]
    public async Task TheItemsAreSplitIntoRunsOfTheMaximumSize_InOrder()
    {
        var ids = Ids(7);
        EnqueueRun(0, [.. ids[..3].Select(Success)]);
        EnqueueRun(0, [.. ids[3..6].Select(Success)]);
        EnqueueRun(0, Success(ids[6]));

        var result = await CreateClient(SmallRuns).DownloadAsync(ids, null, CancellationToken.None);

        await Assert.That(Runner.Requests.Count).IsEqualTo(3);
        await Assert.That(ItemsOf(0)).IsEquivalentTo(ids[..3], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(ItemsOf(1)).IsEquivalentTo(ids[3..6], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(ItemsOf(2)).IsEquivalentTo([ids[6]]);
        await Assert.That(result.Items.All(item => item.IsSuccess)).IsTrue();
        await Assert.That(result.Items.Select(item => item.Id)).IsEquivalentTo(ids, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task EachRunRetriesItsOwnFailedItemsOnce_BeforeTheNextRun()
    {
        var ids = Ids(5);
        EnqueueRun(0, Success(ids[0]), Failure(ids[1]), Success(ids[2]));
        EnqueueRun(0, Success(ids[1]));
        EnqueueRun(0, Success(ids[3]), Failure(ids[4]));
        EnqueueRun(0, Failure(ids[4]));

        var result = await CreateClient(SmallRuns).DownloadAsync(ids, null, CancellationToken.None);

        await Assert.That(Runner.Requests.Count).IsEqualTo(4);
        await Assert.That(ItemsOf(1)).IsEquivalentTo([ids[1]]);
        await Assert.That(ItemsOf(2)).IsEquivalentTo(ids[3..5], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(ItemsOf(3)).IsEquivalentTo([ids[4]]);
        await Assert.That(result.Items.Where(item => !item.IsSuccess).Select(item => item.Id)).IsEquivalentTo([ids[4]]);
    }

    [Test]
    public async Task EachRunIsReported_WhenThereIsMoreThanOne()
    {
        var ids = Ids(4);
        EnqueueRun(0, [.. ids[..3].Select(Success)]);
        EnqueueRun(0, Success(ids[3]));
        var reports = new List<string>();

        _ = await CreateClient(SmallRuns).DownloadAsync(ids, new SynchronousProgress<string>(reports.Add), CancellationToken.None);

        await Assert.That(reports.Where(IsRunRange)).IsEquivalentTo(
            [
                "Downloading Workshop items 1–3 of 4 with SteamCMD",
                "Downloading Workshop items 4–4 of 4 with SteamCMD",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task OneRun_ReportsNoItemRange()
    {
        EnqueueRun(0, Success(1));
        var reports = new List<string>();

        _ = await CreateClient(SmallRuns).DownloadAsync([1UL], new SynchronousProgress<string>(reports.Add), CancellationToken.None);

        await Assert.That(reports.Where(IsRunRange)).IsEmpty();
    }

    [Test]
    public async Task TheStagesOfALaterRun_NameItsItems()
    {
        var ids = Ids(4);
        EnqueueRun(0, [.. ids[..3].Select(Success)]);
        EnqueueRun(0, "Connecting anonymously to Steam Public...OK", Success(ids[3]));
        var reports = new List<string>();

        _ = await CreateClient(SmallRuns).DownloadAsync(ids, new SynchronousProgress<string>(reports.Add), CancellationToken.None);

        await Assert.That(reports).Contains("Starting SteamCMD (Workshop items 4–4 of 4)");
        await Assert.That(reports).Contains("SteamCMD is connecting to Steam (Workshop items 4–4 of 4)");
        await Assert.That(reports).Contains("SteamCMD is downloading Workshop item 1000000004 (4 of 4)");
    }

    private static bool IsRunRange(string report) => report.StartsWith("Downloading Workshop items ", StringComparison.Ordinal);

    [Test]
    public async Task ASteamCmdProblem_StopsTheLaterRuns_AndTheirItemsCarryIt()
    {
        var ids = Ids(5);
        EnqueueRun(127, SteamCmdOutputSamples.Missing32BitLoader);

        var result = await CreateClient(SmallRuns).DownloadAsync(ids, null, CancellationToken.None);

        await Assert.That(Runner.Requests.Count).IsEqualTo(1);
        await Assert.That(result.Problem).IsNotNull();
        await Assert.That(result.Items.All(item => item is SteamCmdItemFailed { Error: var error } && error == result.Problem!.FullText)).IsTrue();
    }

    [Test]
    public async Task CancellingDuringARun_StartsNoLaterRun()
    {
        var ids = Ids(6);
        EnqueueRun(0, [.. ids[..3].Select(Success)]);
        EnqueueRun(0, [.. ids[3..].Select(Success)]);
        using var cancellation = new CancellationTokenSource();
        var progress = new SynchronousProgress<string>(report =>
        {
            if (report.StartsWith("Downloading Workshop items 4", StringComparison.Ordinal))
            {
                cancellation.Cancel();
            }
        });

        await Assert.That(() => CreateClient(SmallRuns).DownloadAsync(ids, progress, cancellation.Token))
            .Throws<OperationCanceledException>();
        await Assert.That(Runner.Requests.Count).IsEqualTo(1);
    }

    [Test]
    public async Task CancellingALaterRun_ReportsTheItemsEarlierRunsDownloaded()
    {
        // CS-A2: the copies of the first run stay in SteamCMD's folder unless the caller learns about them.
        var ids = Ids(5);
        EnqueueRun(0, Success(ids[0]), Failure(ids[1]), Success(ids[2]));
        EnqueueRun(0, Failure(ids[1]));
        EnqueueRun(0, [.. ids[3..].Select(Success)]);
        using var cancellation = new CancellationTokenSource();
        var progress = new SynchronousProgress<string>(report =>
        {
            if (report.StartsWith("Downloading Workshop items 4", StringComparison.Ordinal))
            {
                cancellation.Cancel();
            }
        });

        var exception = await Assert.That(() => CreateClient(SmallRuns).DownloadAsync(ids, progress, cancellation.Token))
            .Throws<SteamCmdDownloadCancelledException>();

        await Assert.That(exception!.Downloaded.Select(item => item.Id)).IsEquivalentTo(
            [ids[0], ids[2]],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(exception.Downloaded.All(item => item.Path is not null)).IsTrue();
        await Assert.That(exception.CancellationToken).IsEqualTo(cancellation.Token);
    }

    [Test]
    public async Task TheDefaultRunSize_KeepsEveryCommandLineFarBelowTheWindowsLimit()
    {
        var ids = Ids(750).Select(id => id + 9_000_000_000UL).ToArray();
        for (var i = 0; i < 25; i++)
        {
            EnqueueRun(0, [.. ids.Skip(i * 30).Take(30).Select(Success)]);
        }

        var result = await CreateClient().DownloadAsync(ids, null, CancellationToken.None);

        await Assert.That(Runner.Requests.Count).IsEqualTo(25);
        await Assert.That(Runner.Requests.Max(request => string.Join(' ', request.Arguments).Length)).IsLessThan(2_000);
        await Assert.That(result.Items.All(item => item.IsSuccess)).IsTrue();
    }
}