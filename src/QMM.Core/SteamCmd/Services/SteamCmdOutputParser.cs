using System.Globalization;
using System.Text.RegularExpressions;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdOutputParser" /> on the two English result lines. They aren't anchored to the start of the
/// line, because SteamCMD writes its "Downloading item ..." progress without a line break before them. The stage
/// lines are matched the same way, except the self-update's bracket, which starts its line.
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

    /// <inheritdoc />
    public SteamCmdStageLine? ParseStageLine(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var downloading = DownloadingLine().Match(line);
        if (downloading.Success && TryParseId(downloading.Groups["id"].Value, out var id))
        {
            return new SteamCmdStageLine(SteamCmdStage.Downloading, id);
        }

        if (ConnectingLine().IsMatch(line))
        {
            return new SteamCmdStageLine(SteamCmdStage.Connecting);
        }

        var updating = UpdatingLine().Match(line);
        if (!updating.Success)
        {
            return null;
        }

        var percent = int.TryParse(updating.Groups["percent"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? Math.Clamp(value, 0, 100)
            : (int?)null;
        return new SteamCmdStageLine(SteamCmdStage.Updating, Percent: percent);
    }

    private static bool TryParseId(string text, out ulong id) =>
        ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id);

    [GeneratedRegex("""Success\. Downloaded item (?<id>\d+) to "(?<path>[^"]+)""", RegexOptions.CultureInvariant)]
    private static partial Regex SuccessLine();

    [GeneratedRegex(@"ERROR! Download item (?<id>\d+) failed \((?<reason>.*)\)", RegexOptions.CultureInvariant)]
    private static partial Regex ErrorLine();

    [GeneratedRegex(@"Downloading item (?<id>\d+)", RegexOptions.CultureInvariant)]
    private static partial Regex DownloadingLine();

    [GeneratedRegex(
        "Connecting anonymously|Logging in|Waiting for client config|Waiting for user info",
        RegexOptions.CultureInvariant)]
    private static partial Regex ConnectingLine();

    // "[ 45%] Downloading update (...)" and "[----] Verifying installation...", in the system language.
    [GeneratedRegex(@"^\s*\[\s*(?:(?<percent>\d{1,3})%|-+)\]", RegexOptions.CultureInvariant)]
    private static partial Regex UpdatingLine();
}