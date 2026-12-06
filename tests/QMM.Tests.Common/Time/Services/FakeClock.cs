using QMM.Core.Time.Abstractions;

namespace QMM.Tests.Common.Time.Services;

/// <summary>
/// <see cref="IClock" /> that stands still until a test moves it.
/// </summary>
public sealed class FakeClock : IClock
{
    /// <summary>
    /// A fixed, arbitrary start time used when a test doesn't care which time it is.
    /// </summary>
    public static readonly DateTimeOffset DefaultStart = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    public FakeClock(DateTimeOffset utcNow)
    {
        UtcNow = utcNow.ToUniversalTime();
    }

    public FakeClock()
        : this(DefaultStart)
    {
    }

    /// <inheritdoc />
    public DateTimeOffset UtcNow { get; private set; }

    /// <summary>
    /// Moves the clock forward by <paramref name="duration" />.
    /// </summary>
    public void Advance(TimeSpan duration) => UtcNow += duration;

    /// <summary>
    /// Sets the clock to <paramref name="utcNow" />.
    /// </summary>
    public void Set(DateTimeOffset utcNow) => UtcNow = utcNow.ToUniversalTime();
}