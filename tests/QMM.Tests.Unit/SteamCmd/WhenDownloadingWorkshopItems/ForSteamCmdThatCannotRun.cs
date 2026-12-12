using QMM.Core.Processes.Exceptions;
using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Models;
using QMM.Tests.Common.SteamCmd.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenDownloadingWorkshopItems;

public sealed class ForSteamCmdThatCannotRun : SteamCmdTestBase
{
    [Test]
    public async Task Missing32BitLibrariesGiveTheHintForEveryItem()
    {
        EnqueueRun(127, SteamCmdOutputSamples.Missing32BitLoader);

        var result = await CreateClient().DownloadAsync([1UL, 2UL], null, CancellationToken.None);

        await Assert.That(result.Problem).IsNotNull();
        await Assert.That(result.Problem!.Message).IsEqualTo("SteamCMD can't start because system libraries are missing.");
        await Assert.That(result.Problem.Hint).IsEqualTo(Hint);
        await Assert.That(result.Items.All(item => item is SteamCmdItemFailed { Error: var error } && error == result.Problem.FullText)).IsTrue();
    }

    [Test]
    public async Task AFailedStartIsAProblemNotAnException()
    {
        Runner.EnqueueFailure(new ProcessStartException("No such file"));

        var result = await CreateClient().DownloadAsync([1UL], null, CancellationToken.None);

        await Assert.That(result.Problem!.Message).IsEqualTo("SteamCMD couldn't be started: No such file");
        await Assert.That(result.Items.Single().IsSuccess).IsFalse();
    }

    [Test]
    public async Task AnUnsetFolderRunsNothing()
    {
        Settings.CurrentValue = new QmmSettings();

        var result = await CreateClient().DownloadAsync([1UL], null, CancellationToken.None);

        await Assert.That(result.Problem!.Message).IsEqualTo("SteamCMD folder: not set");
        await Assert.That(Runner.Requests).IsEmpty();
    }
}