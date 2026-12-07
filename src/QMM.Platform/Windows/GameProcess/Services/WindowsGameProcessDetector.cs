using QMM.Core.GameProcess.Abstractions;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.Windows.GameProcess.Services;

/// <summary>
/// <see cref="IGameProcessDetector" /> for Windows: the game is a process named after one of the game names.
/// </summary>
public sealed class WindowsGameProcessDetector : IGameProcessDetector
{
    private readonly IRunningProcessList _processes;
    private readonly IGameProcessMatcher _matcher;

    public WindowsGameProcessDetector(IRunningProcessList processes, IGameProcessMatcher matcher)
    {
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(matcher);
        _processes = processes;
        _matcher = matcher;
    }

    /// <inheritdoc />
    public Task<RunningProcessInfo?> FindRunningGameAsync(
        IReadOnlyCollection<string> gameNames,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameNames);
        cancellationToken.ThrowIfCancellationRequested();

        // Listing the processes blocks, so keep it off the caller's (UI) thread.
        return Task.Run(
            () => _processes.GetProcesses().FirstOrDefault(process => _matcher.MatchesProcessName(process.Name, gameNames)),
            cancellationToken);
    }
}