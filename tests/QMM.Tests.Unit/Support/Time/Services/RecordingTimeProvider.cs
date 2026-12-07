using Microsoft.Extensions.Time.Testing;

namespace QMM.Tests.Unit.Support.Time.Services;

/// <summary>
/// <see cref="FakeTimeProvider" /> that records every timer (a <c>Task.Delay</c> is one): its due time and whether it was
/// disposed. A test can wait until code running on another thread has started a timer, so it can advance the time
/// without real waiting. The waits fail after <see cref="FailAfter" /> instead of hanging when a regression means no
/// timer comes; the limit only matters on failure.
/// </summary>
public sealed class RecordingTimeProvider : FakeTimeProvider
{
    /// <summary>
    /// How long a wait for a timer or for the work may take before it fails. Generous: it only ends a test that would
    /// otherwise hang.
    /// </summary>
    public static readonly TimeSpan FailAfter = TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim _created = new(0);
    private readonly List<RecordedTimer> _timers = [];
    private readonly Lock _lock = new();

    public RecordingTimeProvider()
    {
    }

    /// <summary>
    /// Starts at <paramref name="start" /> instead of <see cref="FakeTimeProvider" />'s default.
    /// </summary>
    public RecordingTimeProvider(DateTimeOffset start)
        : base(start)
    {
    }

    /// <summary>
    /// The due time of every timer created so far, in order.
    /// </summary>
    public IReadOnlyList<TimeSpan> DueTimes
    {
        get
        {
            lock (_lock)
            {
                return [.. _timers.Select(timer => timer.DueTime)];
            }
        }
    }

    /// <summary>
    /// How many timers were created.
    /// </summary>
    public int Created
    {
        get
        {
            lock (_lock)
            {
                return _timers.Count;
            }
        }
    }

    /// <summary>
    /// How many timers are created and not disposed yet.
    /// </summary>
    public int Live
    {
        get
        {
            lock (_lock)
            {
                return _timers.Count(timer => !timer.IsDisposed);
            }
        }
    }

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new RecordedTimer(base.CreateTimer(callback, state, dueTime, period), dueTime);
        lock (_lock)
        {
            _timers.Add(timer);
        }

        _created.Release();
        return timer;
    }

    /// <summary>
    /// Completes once a timer has been created that no earlier call has waited for; throws a
    /// <see cref="TimeoutException" /> when none comes within <see cref="FailAfter" />.
    /// </summary>
    public async Task WaitForTimerAsync()
    {
        if (!await _created.WaitAsync(FailAfter))
        {
            throw new TimeoutException($"No timer was created within {FailAfter}.");
        }
    }

    /// <summary>
    /// Advances the time by each timer's due time as soon as it is created, until <paramref name="work" /> ends; returns
    /// its result. Throws a <see cref="TimeoutException" /> when the work neither ends nor starts a timer within
    /// <see cref="FailAfter" />.
    /// </summary>
    public async Task<T> AdvanceTimersUntilDoneAsync<T>(Task<T> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        while (true)
        {
            using var stopWaiting = new CancellationTokenSource();
            var created = _created.WaitAsync(FailAfter, stopWaiting.Token);
            if (await Task.WhenAny(work, created) == work)
            {
                // Withdraw the wait, so it can't take the signal of a timer created later.
                await stopWaiting.CancelAsync();
                try
                {
                    await created;
                }
                catch (OperationCanceledException)
                {
                    // The wait was withdrawn; nothing was taken.
                }

                return await work;
            }

            if (!await created)
            {
                throw new TimeoutException($"The work neither ended nor created a timer within {FailAfter}.");
            }

            Advance(DueTimes[^1]);
        }
    }

    private sealed class RecordedTimer : ITimer
    {
        private readonly ITimer _inner;

        public RecordedTimer(ITimer inner, TimeSpan dueTime)
        {
            _inner = inner;
            DueTime = dueTime;
        }

        public TimeSpan DueTime { get; }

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