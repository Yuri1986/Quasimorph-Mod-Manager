using Microsoft.Extensions.Time.Testing;

namespace QMM.Tests.Unit.Support.Time.Services;

/// <summary>
/// <see cref="FakeTimeProvider" /> that records the due time of every timer (a <c>Task.Delay</c> is one) and lets a test
/// wait until code running on another thread has started one, so it can advance the time without real waiting.
/// </summary>
public sealed class SignallingTimeProvider : FakeTimeProvider
{
    private readonly SemaphoreSlim _created = new(0);
    private readonly List<TimeSpan> _dueTimes = [];
    private readonly Lock _lock = new();

    /// <summary>
    /// The due time of every timer created so far, in order.
    /// </summary>
    public IReadOnlyList<TimeSpan> DueTimes
    {
        get
        {
            lock (_lock)
            {
                return [.. _dueTimes];
            }
        }
    }

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        lock (_lock)
        {
            _dueTimes.Add(dueTime);
        }

        _created.Release();
        return timer;
    }

    /// <summary>
    /// Completes once a timer has been created that no earlier call has waited for.
    /// </summary>
    public Task WaitForTimerAsync() => _created.WaitAsync();

    /// <summary>
    /// Advances the time by each timer's due time as soon as it is created, until <paramref name="work" /> ends; returns
    /// its result.
    /// </summary>
    public async Task<T> AdvanceTimersUntilDoneAsync<T>(Task<T> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        while (true)
        {
            var created = _created.WaitAsync();
            if (await Task.WhenAny(work, created) == work)
            {
                return await work;
            }

            Advance(DueTimes[^1]);
        }
    }
}