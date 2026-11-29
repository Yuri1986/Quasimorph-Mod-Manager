using QMM.Core.GameProcess.Abstractions;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.Windows.GameProcess.Services;

/// <summary>
/// <see cref="IGameProcessDetector" /> for Windows: the game is a process named after one of the game names.
/// </summary>
public sealed class WindowsGameProcessDetector(IRunningProcessList processes, IGameProcessMatcher matcher)
    : IGameProcessDetector
{
    /// <inheritdoc />
    public Task<RunningProcessInfo?> FindRunningGameAsync(
        IReadOnlyCollection<string> gameNames,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameNames);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(
            processes.GetProcesses().FirstOrDefault(process => matcher.MatchesProcessName(process.Name, gameNames)));
    }
}