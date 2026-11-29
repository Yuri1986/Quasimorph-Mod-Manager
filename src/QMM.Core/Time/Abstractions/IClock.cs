namespace QMM.Core.Time.Abstractions;

/// <summary>
/// Supplies the current time. Always UTC, so stored times never depend on the machine's time zone.
/// </summary>
public interface IClock
{
    /// <summary>
    /// The current time with a zero UTC offset.
    /// </summary>
    DateTimeOffset UtcNow { get; }
}