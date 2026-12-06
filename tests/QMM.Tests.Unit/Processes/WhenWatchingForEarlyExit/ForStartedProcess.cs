using Microsoft.Extensions.Time.Testing;

using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Core.Processes.Services;
using QMM.Tests.Common.Processes.Services;

namespace QMM.Tests.Unit.Processes.WhenWatchingForEarlyExit;

public class ForStartedProcess
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(3);
    private static readonly ProcessRequest Request = new("game", ["--flag"], "folder");

    private readonly FakeTimeProvider _time = new();
    private readonly FakeProcessStarter _starter = new();

    private EarlyExitWatcher Watcher => new(_starter, _time);

    [Test]
    public async Task StartsTheRequest()
    {
        _starter.Enqueue(0);

        await Watcher.StartAndWatchAsync(Request, Wait, CancellationToken.None);

        await Assert.That(_starter.Requests.Single()).IsEqualTo(Request);
    }

    [Test]
    public async Task AnExitWithinTheWait_ReturnsItsCode()
    {
        var process = _starter.EnqueueRunning();

        var watch = Watcher.StartAndWatchAsync(Request, Wait, CancellationToken.None);
        _time.Advance(Wait - TimeSpan.FromMilliseconds(1));
        process.Exit(5);

        await Assert.That(await watch.WaitAsync(TimeSpan.FromSeconds(10))).IsEqualTo(5);
        await Assert.That(process.IsDisposed).IsTrue();
    }

    [Test]
    public async Task StillRunningAfterTheWait_ReturnsNull_AndReleasesTheHandle()
    {
        var process = _starter.EnqueueRunning();

        var watch = Watcher.StartAndWatchAsync(Request, Wait, CancellationToken.None);
        await Assert.That(watch.IsCompleted).IsFalse();
        _time.Advance(Wait);

        await Assert.That(await watch.WaitAsync(TimeSpan.FromSeconds(10))).IsNull();
        await Assert.That(process.IsDisposed).IsTrue();
    }

    [Test]
    public async Task CancellingStopsTheWait_AndThrows()
    {
        var process = _starter.EnqueueRunning();
        using var cancellation = new CancellationTokenSource();

        var watch = Watcher.StartAndWatchAsync(Request, Wait, cancellation.Token);
        await cancellation.CancelAsync();

        await Assert.That(() => watch.WaitAsync(TimeSpan.FromSeconds(10))).Throws<OperationCanceledException>();
        await Assert.That(process.IsDisposed).IsTrue();
    }

    [Test]
    public async Task AFailedStart_IsPassedOn()
    {
        _starter.EnqueueFailure(new ProcessStartException("missing"));

        await Assert.That(() => Watcher.StartAndWatchAsync(Request, Wait, CancellationToken.None))
            .Throws<ProcessStartException>();
    }
}