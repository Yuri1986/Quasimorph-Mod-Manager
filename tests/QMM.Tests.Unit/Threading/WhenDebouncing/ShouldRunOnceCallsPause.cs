using Microsoft.Extensions.Time.Testing;

using QMM.App.Threading.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Threading.WhenDebouncing;

public sealed class ShouldRunOnceCallsPause
{
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(250);

    private readonly FakeTimeProvider _time = new();
    private readonly RecordingUiDispatcher _dispatcher = new();
    private readonly List<string> _runs = [];
    private readonly UiDebouncer _debouncer;

    public ShouldRunOnceCallsPause()
    {
        _debouncer = new UiDebouncer(_time, _dispatcher);
    }

    [Test]
    public async Task OnlyAfterTheDelay_ThroughTheUiDispatcher()
    {
        _debouncer.Schedule(Delay, () => _runs.Add("a"));

        _time.Advance(Delay - TimeSpan.FromMilliseconds(1));
        var before = _runs.Count;
        _time.Advance(TimeSpan.FromMilliseconds(1));

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(_runs).IsEquivalentTo(["a"]);
        await Assert.That(_dispatcher.Posts).IsGreaterThanOrEqualTo(1);
    }

    [Test]
    public async Task OnlyTheLastAction_WhenACallComesBeforeTheDelayEnds()
    {
        _debouncer.Schedule(Delay, () => _runs.Add("a"));
        _time.Advance(TimeSpan.FromMilliseconds(200));
        _debouncer.Schedule(Delay, () => _runs.Add("b"));

        _time.Advance(TimeSpan.FromMilliseconds(100));
        var afterTheFirstDelay = _runs.Count;
        _time.Advance(TimeSpan.FromMilliseconds(150));

        await Assert.That(afterTheFirstDelay).IsEqualTo(0);
        await Assert.That(_runs).IsEquivalentTo(["b"]);
    }

    [Test]
    public async Task AtOnceAndOnlyOnce_WhenFlushed()
    {
        _debouncer.Schedule(Delay, () => _runs.Add("a"));

        var flushed = _debouncer.Flush();
        _time.Advance(Delay);
        var flushedAgain = _debouncer.Flush();

        await Assert.That(flushed).IsTrue();
        await Assert.That(flushedAgain).IsFalse();
        await Assert.That(_runs).IsEquivalentTo(["a"]);
    }

    [Test]
    public async Task Never_WhenCancelled()
    {
        _debouncer.Schedule(Delay, () => _runs.Add("a"));

        _debouncer.Cancel();
        _time.Advance(Delay);

        await Assert.That(_runs).IsEmpty();
        await Assert.That(_debouncer.Flush()).IsFalse();
    }

    [Test]
    public async Task OnlyOnce_WhenAnActionScheduledAfterAFlushEndsItsOwnDelay()
    {
        _debouncer.Schedule(Delay, () => _runs.Add("a"));
        _time.Advance(TimeSpan.FromMilliseconds(100));
        _debouncer.Flush();
        _debouncer.Schedule(Delay, () => _runs.Add("b"));

        _time.Advance(TimeSpan.FromMilliseconds(150));
        var whenTheFirstDelayEnds = _runs.ToList();
        _time.Advance(TimeSpan.FromMilliseconds(100));

        await Assert.That(whenTheFirstDelayEnds).IsEquivalentTo(["a"]);
        await Assert.That(_runs).IsEquivalentTo(["a", "b"]);
    }
}