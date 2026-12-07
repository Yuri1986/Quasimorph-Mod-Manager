using System.Globalization;

using QMM.Core.SteamCmd.Models;

namespace QMM.Tests.Unit.SteamCmd.WhenDownloadingWorkshopItems;

public sealed class ForMissingLibraryLineInASuccessfulRun : SteamCmdTestBase
{
    private static string Success(ulong id) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"Downloading item {id} ...Success. Downloaded item {id} to \"{{folder}}/steamapps/workshop/content/2059170/{id}\" (10 bytes)");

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