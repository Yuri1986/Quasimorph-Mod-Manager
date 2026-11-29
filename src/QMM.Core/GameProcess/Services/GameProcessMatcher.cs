using QMM.Core.GameProcess.Abstractions;

namespace QMM.Core.GameProcess.Services;

/// <summary>
/// <see cref="IGameProcessMatcher" /> for the rules in the spec's "Platform specifics", Game running.
/// </summary>
public sealed class GameProcessMatcher : IGameProcessMatcher
{
    private const string ExeSuffix = ".exe";

    /// <inheritdoc />
    public bool MatchesProcessName(string processName, IReadOnlyCollection<string> gameNames)
    {
        ArgumentNullException.ThrowIfNull(processName);
        ArgumentNullException.ThrowIfNull(gameNames);

        var name = WithoutExe(processName.Trim());
        return name.Length > 0
            && gameNames.Any(gameName => string.Equals(name, WithoutExe(gameName.Trim()), StringComparison.OrdinalIgnoreCase));
    }

    /// <inheritdoc />
    public bool MatchesCommandLine(string commandLine, IReadOnlyCollection<string> gameNames)
    {
        ArgumentNullException.ThrowIfNull(commandLine);
        ArgumentNullException.ThrowIfNull(gameNames);

        return gameNames
            .Select(gameName => gameName.Trim())
            .Where(gameName => gameName.Length > ExeSuffix.Length
                && gameName.EndsWith(ExeSuffix, StringComparison.OrdinalIgnoreCase))
            .Any(gameName => ContainsAsFileName(commandLine, gameName));
    }

    private static string WithoutExe(string name) =>
        name.EndsWith(ExeSuffix, StringComparison.OrdinalIgnoreCase) ? name[..^ExeSuffix.Length] : name;

    private static bool ContainsAsFileName(string commandLine, string fileName)
    {
        var start = 0;
        while ((start = commandLine.IndexOf(fileName, start, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            var end = start + fileName.Length;
            var startsAtBoundary = start == 0 || commandLine[start - 1] is ' ' or '/' or '\\';
            var endsAtBoundary = end == commandLine.Length || commandLine[end] == ' ';
            if (startsAtBoundary && endsAtBoundary)
            {
                return true;
            }

            start++;
        }

        return false;
    }
}