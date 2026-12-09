using NSubstitute;

using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Core.SteamCmd.Models;

namespace QMM.Tests.Unit.Queue.WhenShowingDownloadActivity;

/// <summary>
/// The queue runner marks the items it hands to SteamCMD as downloading, and forgets each once its outcome is in.
/// </summary>
public class ForRunningDownload : QueueRunnerTestBase
{
    [Test]
    public async Task TheItems_AreDownloadingWhileSteamCmdRuns_AndForgottenAfterwards()
    {
        Publish(1000001, "One", "One");
        Queue.With(Entry(1000001), Entry(1000002));
        var during = new List<QueueEntryActivity?>();
        SteamCmd.DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            during.Add(Activity.Of(new WorkshopModSource(1000001).Key));
            return new SteamCmdDownloadResult(
                [.. call.Arg<IEnumerable<ulong>>().Select(id => new SteamCmdItemResult(id, DownloadPath(id), null))],
                null);
        });

        _ = await Runner.RunAsync();

        await Assert.That(during).IsEquivalentTo(new QueueEntryActivity?[] { QueueEntryActivity.Downloading });
        await Assert.That(Activity.Of(new WorkshopModSource(1000001).Key)).IsNull();
        // 1000002 isn't published, so it failed before SteamCMD and was never downloading.
        await Assert.That(Activity.Of(new WorkshopModSource(1000002).Key)).IsNull();
    }
}