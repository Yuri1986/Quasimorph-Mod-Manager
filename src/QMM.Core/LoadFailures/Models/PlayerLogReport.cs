namespace QMM.Core.LoadFailures.Models;

/// <summary>
/// The load failures in <c>Player.log</c>, which the game rewrites at every launch.
/// </summary>
/// <param name="LoggedAt">When the log was last written (UTC): the last game launch. Unity's log lines carry no time.</param>
/// <param name="Failures">One entry per folder that failed to load, in log order.</param>
public sealed record PlayerLogReport(DateTimeOffset LoggedAt, IReadOnlyList<ModLoadFailure> Failures);