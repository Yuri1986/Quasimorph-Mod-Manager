using QMM.Core.LoadFailures.Models;

namespace QMM.Core.LoadFailures.Abstractions;

/// <summary>
/// Finds the mod load failures in the text of <c>Player.log</c>.
/// </summary>
public interface IPlayerLogParser
{
    /// <summary>
    /// Reads every <c>Failed init mod in Mods\&lt;folder&gt; directory, reason: ...</c> line, one line at a time, so
    /// the log is never held in memory as a whole.
    /// </summary>
    /// <returns>One entry per folder (the first line about it), in log order.</returns>
    Task<IReadOnlyList<ModLoadFailure>> ParseAsync(TextReader log, CancellationToken cancellationToken = default);
}