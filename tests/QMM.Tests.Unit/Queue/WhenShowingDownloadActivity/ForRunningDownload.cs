using NSubstitute;

using QMM.Core.Library.Models;
using QMM.Core.Queue.Exceptions;
using QMM.Core.Queue.Models;
using QMM.Core.SteamCmd.Models;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Queue.WhenShowingDownloadActivity;

/// <summary>
/// The queue runner marks the items it hands to SteamCMD as downloading, and forgets each once its outcome is in, or
/// when the run ends early (cancelled or failed) without one.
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

    [Test]
    public async Task ACancelledRun_ForgetsTheItemsItNeverFinished()
    {
        Publish(1000001, "One", "One");
        Publish(1000002, "Two", "Two");
        Queue.With(Entry(1000001), Entry(1000002));
        using var cancellation = new CancellationTokenSource();
        var progress = new SynchronousProgress<string>(report =>
        {
            if (report == "Installing Two")
            {
                cancellation.Cancel();
            }
        });

        await Assert.That(() => Runner.RunAsync(progress, cancellation.Token)).Throws<QueueRunCancelledException>();

        await Assert.That(Activity.Of(new WorkshopModSource(1000001).Key)).IsNull();
        await Assert.That(Activity.Of(new WorkshopModSource(1000002).Key)).IsNull();
    }

    [Test]
    public async Task ARunThatFailsUnexpectedly_ForgetsEveryItem()
    {
        Publish(1000001, "One", "One");
        Queue.With(Entry(1000001));
        SteamCmd.DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns<Task<SteamCmdDownloadResult>>(_ => throw new InvalidOperationException("Unexpected."));

        await Assert.That(() => Runner.RunAsync()).Throws<InvalidOperationException>();

        await Assert.That(Activity.Of(new WorkshopModSource(1000001).Key)).IsNull();
    }
}