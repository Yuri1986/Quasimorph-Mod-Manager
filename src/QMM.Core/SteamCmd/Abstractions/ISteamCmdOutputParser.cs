using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Reads SteamCMD's result lines and the lines that show how far a run has got. SteamCMD prints localized text, so
/// only the stable English result lines count for results.
/// </summary>
public interface ISteamCmdOutputParser
{
    /// <summary>
    /// Parses <c>Success. Downloaded item &lt;id&gt; to "&lt;path&gt;"</c> and
    /// <c>ERROR! Download item &lt;id&gt; failed (&lt;reason&gt;)</c>.
    /// </summary>
    /// <returns>The item's result, or <see langword="null" /> for any other line.</returns>
    SteamCmdItemResult? ParseResultLine(string line);

    /// <summary>
    /// Recognises the lines that show a run's stage: the self-update's <c>[ 45%]</c> and <c>[----]</c> lines (in any
    /// language), the English login lines (<c>Connecting anonymously ...</c>, <c>Logging in ...</c>,
    /// <c>Waiting for client config ...</c>, <c>Waiting for user info ...</c>) and <c>Downloading item &lt;id&gt;</c>.
    /// Only for showing progress: results come from <see cref="ParseResultLine" />.
    /// </summary>
    /// <returns>The line's stage, or <see langword="null" /> for any other line.</returns>
    SteamCmdStageLine? ParseStageLine(string line);
}