using QMM.Core.Time.Abstractions;

namespace QMM.Core.Time.Services;

/// <summary>
/// <see cref="IClock" /> backed by the system clock.
/// </summary>
public sealed class SystemClock : IClock
{
    /// <inheritdoc />
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}