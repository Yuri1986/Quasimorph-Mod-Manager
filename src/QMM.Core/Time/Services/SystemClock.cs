using QMM.Core.Time.Abstractions;

namespace QMM.Core.Time.Services;

/// <summary>
/// <see cref="IClock" /> backed by the system clock.
/// </summary>
public sealed class SystemClock : IClock
{
    // The real clock behind IClock: the one place that reads the system time (BannedSymbols.txt, ADR 0019).
#pragma warning disable RS0030
    /// <inheritdoc />
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
#pragma warning restore RS0030
}