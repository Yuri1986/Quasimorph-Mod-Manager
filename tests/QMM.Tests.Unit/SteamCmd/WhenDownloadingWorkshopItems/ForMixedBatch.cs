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

        await CreateClient().DownloadAsync([Downloaded, Failed, Downloaded, Silent], CancellationToken.None);

        var request = Runner.Requests.Single();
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

        var result = await CreateClient().DownloadAsync([Downloaded, Failed, Silent], CancellationToken.None);

        await Assert.That(result.Problem).IsNull();
        await Assert.That(result.Items.Select(item => item.Id)).IsEquivalentTo([Downloaded, Failed, Silent]);
        await Assert.That(result.Items[0]).IsEqualTo(new SteamCmdItemResult(
            Downloaded,
            $"{Folder}/steamapps/workshop/content/2059170/3348894966",
            null));
        await Assert.That(result.Items[1].Error).IsEqualTo("SteamCMD: download failed (File Not Found)");
        await Assert.That(result.Items[2].IsSuccess).IsFalse();
        await Assert.That(result.Items[2].Error).IsEqualTo("SteamCMD reported no result for this item.");
    }

    [Test]
    public async Task ANonZeroExitDoesNotOverrideTheResultLines()
    {
        EnqueueRun(5, SteamCmdOutputSamples.MixedBatch);

        var result = await CreateClient().DownloadAsync([Downloaded], CancellationToken.None);

        await Assert.That(result.Items.Single().IsSuccess).IsTrue();
    }

    [Test]
    public async Task ResultLinesForItemsNotAskedForAreIgnored()
    {
        EnqueueRun(0, SteamCmdOutputSamples.MixedBatch);

        var result = await CreateClient().DownloadAsync([Silent], CancellationToken.None);

        await Assert.That(result.Items.Single().Id).IsEqualTo(Silent);
        await Assert.That(result.Items.Single().IsSuccess).IsFalse();
    }

    [Test]
    public async Task NoIdsRunsNothing()
    {
        var result = await CreateClient().DownloadAsync([], CancellationToken.None);

        await Assert.That(result.Items).IsEmpty();
        await Assert.That(Runner.Requests).IsEmpty();
    }
}