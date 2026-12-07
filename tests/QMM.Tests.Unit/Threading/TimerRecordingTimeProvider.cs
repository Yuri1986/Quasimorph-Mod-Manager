using Microsoft.Extensions.Time.Testing;

namespace QMM.Tests.Unit.Threading;

/// <summary>
/// A <see cref="FakeTimeProvider" /> that counts the timers created and how many of them were disposed.
/// </summary>
public sealed class TimerRecordingTimeProvider : FakeTimeProvider
{
    private readonly List<RecordedTimer> _timers = [];

    /// <summary>
    /// How many timers were created.
    /// </summary>
    public int Created => _timers.Count;

    /// <summary>
    /// How many timers are created and not disposed yet.
    /// </summary>
    public int Live => _timers.Count(timer => !timer.IsDisposed);

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new RecordedTimer(base.CreateTimer(callback, state, dueTime, period));
        _timers.Add(timer);
        return timer;
    }

    private sealed class RecordedTimer : ITimer
    {
        private readonly ITimer _inner;

        public RecordedTimer(ITimer inner)
        {
            _inner = inner;
        }

        public bool IsDisposed { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period) => _inner.Change(dueTime, period);

        public void Dispose()
        {
            IsDisposed = true;
            _inner.Dispose();
        }

        public ValueTask DisposeAsync()
        {
            IsDisposed = true;
            return _inner.DisposeAsync();
        }
    }
}