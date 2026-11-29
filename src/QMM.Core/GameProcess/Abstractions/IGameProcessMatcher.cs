namespace QMM.Core.GameProcess.Abstractions;

/// <summary>
/// Decides whether a process is the game, from the "Game process names" setting.
/// </summary>
public interface IGameProcessMatcher
{
    /// <summary>
    /// <see langword="true" /> when <paramref name="processName" /> equals one of <paramref name="gameNames" />,
    /// ignoring case and a trailing <c>.exe</c> on either side.
    /// </summary>
    bool MatchesProcessName(string processName, IReadOnlyCollection<string> gameNames);

    /// <summary>
    /// <see langword="true" /> when <paramref name="commandLine" /> contains, as a whole file name, one of the
    /// <paramref name="gameNames" /> that end in <c>.exe</c> (the game under Wine, Proton or CrossOver). The name may
    /// follow the start, a space, <c>/</c> or <c>\</c>, and must be followed by the end or a space. Case is ignored.
    /// </summary>
    bool MatchesCommandLine(string commandLine, IReadOnlyCollection<string> gameNames);
}