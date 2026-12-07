using System.Globalization;
using System.Text.RegularExpressions;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdOutputParser" /> on the two English result lines. They aren't anchored to the start of the
/// line, because SteamCMD writes its "Downloading item ..." progress without a line break before them.
/// </summary>
public sealed partial class SteamCmdOutputParser : ISteamCmdOutputParser
{
    /// <inheritdoc />
    public SteamCmdItemResult? ParseResultLine(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var success = SuccessLine().Match(line);
        if (success.Success && TryParseId(success.Groups["id"].Value, out var downloaded))
        {
            return new SteamCmdItemResult(downloaded, success.Groups["path"].Value, null);
        }

        var failure = ErrorLine().Match(line);
        if (!failure.Success || !TryParseId(failure.Groups["id"].Value, out var failed))
        {
            return null;
        }

        var reason = failure.Groups["reason"].Value.Trim();
        return new SteamCmdItemResult(failed, null, $"SteamCMD: download failed ({reason})", reason);
    }

    private static bool TryParseId(string text, out ulong id) =>
        ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id);

    [GeneratedRegex("""Success\. Downloaded item (?<id>\d+) to "(?<path>[^"]+)""", RegexOptions.CultureInvariant)]
    private static partial Regex SuccessLine();

    [GeneratedRegex(@"ERROR! Download item (?<id>\d+) failed \((?<reason>.*)\)", RegexOptions.CultureInvariant)]
    private static partial Regex ErrorLine();
}