using QMM.Core.SteamCmd.Models;

using static QMM.Tests.Unit.SteamCmd.SteamCmdOutputSamples;

namespace QMM.Tests.Unit.SteamCmd.WhenDownloadingWorkshopItems;

public sealed class ForMissingLibraryLineInASuccessfulRun : SteamCmdTestBase
{
    [Test]
    public async Task ARunThatExitsWithZeroIsNoProblem_AndLaterRunsStillRun()
    {
        EnqueueRun(0, [Success(1), .. SteamCmdOutputSamples.Missing32BitLibrary]);
        EnqueueRun(0, Success(2));

        var result = await CreateClient(new SteamCmdOptions { MaxItemsPerRun = 1 })
            .DownloadAsync([1UL, 2UL], null, CancellationToken.None);

        await Assert.That(result.Problem).IsNull();
        await Assert.That(Runner.Requests.Count).IsEqualTo(2);
        await Assert.That(result.Items.All(item => item.IsSuccess)).IsTrue();
    }
}