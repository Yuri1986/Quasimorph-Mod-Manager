using QMM.App.Threading.Services;
using QMM.Tests.Common.Threading.Services;
using QMM.Tests.Unit.Support.Time.Services;

namespace QMM.Tests.Unit.Threading.WhenDebouncing;

public sealed class ShouldReleaseSupersededWaits
{
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(250);

    private readonly RecordingTimeProvider _time = new();
    private readonly UiDebouncer _debouncer;

    public ShouldReleaseSupersededWaits()
    {
        _debouncer = new UiDebouncer(_time, new RecordingUiDispatcher());
    }

    [Test]
    public async Task AtOnce_WhenAnotherCallComes()
    {
        _debouncer.Schedule(Delay, () => { });
        _debouncer.Schedule(Delay, () => { });
        _debouncer.Schedule(Delay, () => { });

        await Assert.That(_time.Created).IsEqualTo(3);
        await Assert.That(_time.Live).IsEqualTo(1);
    }

    [Test]
    public async Task AtOnce_WhenFlushed()
    {
        _debouncer.Schedule(Delay, () => { });

        _debouncer.Flush();

        await Assert.That(_time.Live).IsEqualTo(0);
    }

    [Test]
    public async Task AtOnce_WhenCancelled()
    {
        _debouncer.Schedule(Delay, () => { });

        _debouncer.Cancel();

        await Assert.That(_time.Live).IsEqualTo(0);
    }
}