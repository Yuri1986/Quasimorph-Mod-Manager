namespace QMM.Core.LoadFailures.Models;

/// <summary>
/// The load failures in <c>Player.log</c>, which the game rewrites at every launch.
/// </summary>
/// <param name="LoggedAt">When the log was last written (UTC): the last game launch. Unity's log lines carry no time.</param>
/// <param name="Failures">One entry per folder that failed to load, in log order.</param>
/// <param name="Path">The full path of the log that was read, or <see langword="null" /> when not known.</param>
public sealed record PlayerLogReport(DateTimeOffset LoggedAt, IReadOnlyList<ModLoadFailure> Failures, string? Path = null);