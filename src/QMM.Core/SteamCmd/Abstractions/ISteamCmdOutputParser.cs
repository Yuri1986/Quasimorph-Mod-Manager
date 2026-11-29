using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Reads SteamCMD's result lines. SteamCMD prints localized text, so only the stable English result lines count.
/// </summary>
public interface ISteamCmdOutputParser
{
    /// <summary>
    /// Parses <c>Success. Downloaded item &lt;id&gt; to "&lt;path&gt;"</c> and
    /// <c>ERROR! Download item &lt;id&gt; failed (&lt;reason&gt;)</c>.
    /// </summary>
    /// <returns>The item's result, or <see langword="null" /> for any other line.</returns>
    SteamCmdItemResult? ParseResultLine(string line);
}