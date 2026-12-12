using Microsoft.Extensions.Logging;

using QMM.Core.SteamCmd.Models;

namespace QMM.Tests.Unit.SteamCmd.WhenDownloadingWorkshopItems;

public sealed class ForMixedBatch : SteamCmdTestBase
{
    private const ulong Downloaded = SteamCmdOutputSamples.Downloaded;
    private const ulong Failed = SteamCmdOutputSamples.Failed;
    private const ulong Silent = SteamCmdOutputSamples.Silent;

    [Test]
    public async Task RunsOneAnonymousBatchedCallWithEachIdOnce()
    {
        EnqueueRun(0, SteamCmdOutputSamples.MixedBatch);
        EnqueueRun(0);

        await CreateClient().DownloadAsync([Downloaded, Failed, Downloaded, Silent], null, CancellationToken.None);

        var request = Runner.Requests[0];
        await Assert.That(request.FileName).IsEqualTo(FileSystem.Path.Combine(Folder, "steamcmd.sh"));
        await Assert.That(request.WorkingDirectory).IsEqualTo(Folder);
        await Assert.That(request.Arguments).IsEquivalentTo(
            [
                "+login", "anonymous",
                "+workshop_download_item", "2059170", "3348894966",
                "+workshop_download_item", "2059170", "1000000001",
                "+workshop_download_item", "2059170", "1000000002",
                "+quit",
            ]);
    }

    [Test]
    public async Task ReportsEachItemFromItsResultLineAndAMissingLineAsFailure()
    {
        EnqueueRun(0, SteamCmdOutputSamples.MixedBatch);
        EnqueueRun(0);

        var result = await CreateClient().DownloadAsync([Downloaded, Failed, Silent], null, CancellationToken.None);

        await Assert.That(result.Problem).IsNull();
        await Assert.That(result.Items.Select(item => item.Id)).IsEquivalentTo([Downloaded, Failed, Silent]);
        await Assert.That(result.Items[0]).IsEqualTo(new SteamCmdItemDownloaded(
            Downloaded,
            $"{Folder}/steamapps/workshop/content/2059170/3348894966"));
        await Assert.That(((SteamCmdItemFailed)result.Items[1]).Error).IsEqualTo("SteamCMD: download failed (File Not Found)");
        await Assert.That(result.Items[2].IsSuccess).IsFalse();
        await Assert.That(((SteamCmdItemFailed)result.Items[2]).Error).IsEqualTo("SteamCMD reported no result for this item.");
    }

    [Test]
    public async Task LogsEachFailedItemOnlyAtDebug()
    {
        // CS-D4: the Workshop items installer turns a failed item into its failed outcome and logs the warning there.
        EnqueueRun(0, SteamCmdOutputSamples.MixedBatch);
        EnqueueRun(0);

        _ = await CreateClient().DownloadAsync([Downloaded, Failed, Silent], null, CancellationToken.None);

        var records = ClientLogger.Collector.GetSnapshot();
        await Assert.That(records.Any(record => record.Level >= LogLevel.Warning)).IsFalse();
        await Assert.That(records.Count(record =>
            record.Level == LogLevel.Debug && record.Message.Contains("wasn't downloaded", StringComparison.Ordinal))).IsEqualTo(2);
    }

    [Test]
    public async Task RetriesOnlyTheFailedItemsOnceInASecondCall()
    {
        EnqueueRun(0, SteamCmdOutputSamples.MixedBatch);
        EnqueueRun(0, "Downloading item 1000000001 ...Success. Downloaded item 1000000001 to \"{folder}/x/1000000001\" (9 bytes)");

        var result = await CreateClient().DownloadAsync([Downloaded, Failed, Silent], null, CancellationToken.None);

        await Assert.That(Runner.Requests.Count).IsEqualTo(2);
        await Assert.That(Runner.Requests[1].Arguments).IsEquivalentTo(
            [
                "+login", "anonymous",
                "+workshop_download_item", "2059170", "1000000001",
                "+workshop_download_item", "2059170", "1000000002",
                "+quit",
            ]);
        await Assert.That(((SteamCmdItemDownloaded)result.Items[1]).Path).IsEqualTo($"{Folder}/x/1000000001");
        await Assert.That(result.Items[2].IsSuccess).IsFalse();
    }

    [Test]
    public async Task NoRetryWhenEverythingDownloaded()
    {
        EnqueueRun(0, SteamCmdOutputSamples.MixedBatch);

        await CreateClient().DownloadAsync([Downloaded], null, CancellationToken.None);

        await Assert.That(Runner.Requests.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ANonZeroExitDoesNotOverrideTheResultLines()
    {
        EnqueueRun(5, SteamCmdOutputSamples.MixedBatch);

        var result = await CreateClient().DownloadAsync([Downloaded], null, CancellationToken.None);

        await Assert.That(result.Items.Single().IsSuccess).IsTrue();
    }

    [Test]
    public async Task ResultLinesForItemsNotAskedForAreIgnored()
    {
        EnqueueRun(0, SteamCmdOutputSamples.MixedBatch);
        EnqueueRun(0);

        var result = await CreateClient().DownloadAsync([Silent], null, CancellationToken.None);

        await Assert.That(result.Items.Single().Id).IsEqualTo(Silent);
        await Assert.That(result.Items.Single().IsSuccess).IsFalse();
    }

    [Test]
    public async Task NoIdsRunsNothing()
    {
        var result = await CreateClient().DownloadAsync([], null, CancellationToken.None);

        await Assert.That(result.Items).IsEmpty();
        await Assert.That(Runner.Requests).IsEmpty();
    }
}