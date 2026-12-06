using NSubstitute;

using QMM.Core.SelfUpdate.Models;
using QMM.Core.Settings.Models;

using Velopack;

namespace QMM.Tests.Unit.SelfUpdate.WhenUpdatingQmm;

public class ForVelopackCopies : VelopackTestBase
{
    private static readonly SelfUpdateOffer Offer = new(
        "0.1.0",
        "0.1.1",
        "Fixes.",
        new Uri("https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases/tag/v0.1.1"),
        UpdatesInPlace: true);

    [Test]
    public async Task UpdateNow_Downloads_ThenAppliesOnExit()
    {
        var update = Update("0.1.1");
        Offers(update);
        Manager.DownloadUpdatesAsync(update, QmmUpdateChannel.ReleaseCandidate, Arg.Any<Action<int>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var report = call.Arg<Action<int>>();
                report(50);
                report(100);
                return Task.CompletedTask;
            });
        var progress = new List<int>();

        var outcome = await Service.UpdateAsync(Offer, QmmUpdateChannel.ReleaseCandidate, new SynchronousProgress(progress.Add));

        await Assert.That(outcome).IsEqualTo(SelfUpdateOutcome.Restarting);
        await Assert.That(progress).IsEquivalentTo([50, 100]);
        Manager.Received(1).ApplyOnExitAndRestart(update.TargetFullRelease);
    }

    [Test]
    public async Task ACancelledDownload_AppliesNothing()
    {
        var update = Update("0.1.1");
        Offers(update);
        using var cancellation = new CancellationTokenSource();
        Manager.DownloadUpdatesAsync(update, QmmUpdateChannel.Stable, Arg.Any<Action<int>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                cancellation.Cancel();
                return Task.FromCanceled(call.Arg<CancellationToken>());
            });

        await Assert.That(() => Service.UpdateAsync(Offer, QmmUpdateChannel.Stable, progress: null, cancellation.Token))
            .Throws<OperationCanceledException>();

        Manager.DidNotReceiveWithAnyArgs().ApplyOnExitAndRestart(default!);
    }

    [Test]
    public async Task AFailedDownload_AppliesNothing()
    {
        var update = Update("0.1.1");
        Offers(update);
        Manager.DownloadUpdatesAsync(update, QmmUpdateChannel.Stable, Arg.Any<Action<int>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new HttpRequestException("Connection reset.")));

        await Assert.That(() => Service.UpdateAsync(Offer, QmmUpdateChannel.Stable, progress: null))
            .Throws<HttpRequestException>();

        Manager.DidNotReceiveWithAnyArgs().ApplyOnExitAndRestart(default!);
    }

    [Test]
    public async Task AnUpdateNoLongerOffered_Fails()
    {
        Offers(null);

        await Assert.That(() => Service.UpdateAsync(Offer, QmmUpdateChannel.Stable, progress: null))
            .Throws<InvalidOperationException>();

        await Manager.DidNotReceiveWithAnyArgs().DownloadUpdatesAsync(default!, default, default!, default);
    }

    /// <summary>
    /// Reports at once, unlike <see cref="Progress{T}" />, which posts to the thread pool.
    /// </summary>
    private sealed class SynchronousProgress : IProgress<int>
    {
        private readonly Action<int> _report;

        public SynchronousProgress(Action<int> report)
        {
            _report = report;
        }

        public void Report(int value) => _report(value);
    }
}