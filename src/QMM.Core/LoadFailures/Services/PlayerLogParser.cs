using System.Text.RegularExpressions;

using QMM.Core.AppData.Abstractions;
using QMM.Core.LoadFailures.Abstractions;
using QMM.Core.LoadFailures.Models;

namespace QMM.Core.LoadFailures.Services;

/// <summary>
/// <see cref="IPlayerLogParser" /> for lines such as
/// <c>Failed init mod in Mods\MCM directory, reason: System.IO.FileNotFoundException: ...</c>. The folder may be
/// preceded by a path, use either slash and any case of <c>Mods</c> (the folder is <c>mods</c> on disk). A folder that
/// fails more than once is listed once; folder names are compared the way the OS compares paths
/// (<see cref="IAppDataLocation.PathComparison" />), so on Linux <c>Mod</c> and <c>mod</c> are listed apart.
/// </summary>
public sealed partial class PlayerLogParser : IPlayerLogParser
{
    private readonly StringComparer _folderComparer;

    public PlayerLogParser(IAppDataLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        _folderComparer = StringComparer.FromComparison(location.PathComparison);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ModLoadFailure>> ParseAsync(TextReader log, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(log);

        var failures = new List<ModLoadFailure>();
        var folders = new HashSet<string>(_folderComparer);
        while (await log.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            var match = FailureLine().Match(line);
            if (match.Success && folders.Add(match.Groups["folder"].Value))
            {
                failures.Add(new ModLoadFailure(match.Groups["folder"].Value, match.Groups["reason"].Value.Trim()));
            }
        }

        return failures;
    }

    [GeneratedRegex(
        @"Failed init mod in (?:.*[\\/])?mods[\\/](?<folder>.+?)[\\/]? directory, reason:(?<reason>.*)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FailureLine();
}