using QMM.Core.LoadFailures.Models;

namespace QMM.Core.LoadFailures.Abstractions;

/// <summary>
/// Finds the mod load failures in the text of <c>Player.log</c>.
/// </summary>
public interface IPlayerLogParser
{
    /// <summary>
    /// Reads every <c>Failed init mod in Mods\&lt;folder&gt; directory, reason: ...</c> line.
    /// </summary>
    /// <returns>One entry per folder (the first line about it), in log order.</returns>
    IReadOnlyList<ModLoadFailure> Parse(TextReader log);
}