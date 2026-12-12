using QMM.Core.SteamCmd.Models;
using QMM.Tests.Common.SteamCmd.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenDownloadingWorkshopItems;

public sealed class ForMissingLibraryOutputOnAnotherOs : SteamCmdTestBase
{
    public ForMissingLibraryOutputOnAnotherOs()
    {
        Platform = Platform with { MissingLibraryHint = null };
    }

    [Test]
    public async Task WithoutAHintTheItemsJustLackResults()
    {
        EnqueueRun(1, SteamCmdOutputSamples.Missing32BitLibrary);
        EnqueueRun(1, SteamCmdOutputSamples.Missing32BitLibrary);

        var result = await CreateClient().DownloadAsync([1UL], null, CancellationToken.None);

        await Assert.That(result.Problem).IsNull();
        await Assert.That(((SteamCmdItemFailed)result.Items.Single()).Error).IsEqualTo("SteamCMD reported no result for this item.");
    }
}