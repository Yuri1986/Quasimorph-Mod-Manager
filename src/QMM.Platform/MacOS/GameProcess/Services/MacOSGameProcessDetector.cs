using System.Globalization;

using QMM.Core.GameProcess.Abstractions;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.MacOS.GameProcess.Services;

/// <summary>
/// <see cref="IGameProcessDetector" /> for macOS: a native process named after one of the game names, or any process
/// whose arguments (from <c>ps</c>) contain the Windows executable (CrossOver, Wine).
/// </summary>
public sealed class MacOSGameProcessDetector(
    IRunningProcessList processes,
    IGameProcessMatcher matcher,
    IProcessRunner processRunner) : IGameProcessDetector
{
    /// <inheritdoc />
    public async Task<RunningProcessInfo?> FindRunningGameAsync(
        IReadOnlyCollection<string> gameNames,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameNames);
        cancellationToken.ThrowIfCancellationRequested();

        var running = processes.GetProcesses();
        var byName = running.FirstOrDefault(process => matcher.MatchesProcessName(process.Name, gameNames));
        if (byName is not null)
        {
            return byName;
        }

        if (!gameNames.Any(name => name.Trim().EndsWith(".exe", StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        var lines = new List<string>();
        try
        {
            // pid= and args= drop the header line; -ww doesn't cut long command lines.
            await processRunner.RunAsync(
                new ProcessRequest("ps", ["-axww", "-o", "pid=,args="]),
                line =>
                {
                    if (line.Stream == ProcessOutputStream.StandardOutput)
                    {
                        lines.Add(line.Text);
                    }
                },
                cancellationToken);
        }
        catch (ProcessStartException)
        {
            return null;
        }

        foreach (var line in lines)
        {
            var trimmed = line.TrimStart();
            var space = trimmed.IndexOf(' ', StringComparison.Ordinal);
            if (space <= 0
                || !int.TryParse(trimmed.AsSpan(0, space), NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            {
                continue;
            }

            var commandLine = trimmed[(space + 1)..].Trim();
            if (matcher.MatchesCommandLine(commandLine, gameNames))
            {
                var name = running.FirstOrDefault(process => process.Id == id)?.Name ?? commandLine;
                return new RunningProcessInfo(id, name);
            }
        }

        return null;
    }
}