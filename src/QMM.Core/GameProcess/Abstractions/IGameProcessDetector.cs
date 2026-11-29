using QMM.Core.Processes.Models;

namespace QMM.Core.GameProcess.Abstractions;

/// <summary>
/// Finds the running game, natively or under Wine, Proton or CrossOver.
/// </summary>
public interface IGameProcessDetector
{
    /// <summary>
    /// Returns the first running process that is the game, or <see langword="null" /> when the game isn't running.
    /// </summary>
    /// <param name="gameNames">The "Game process names" setting, for example <c>Quasimorph.exe</c> and <c>Quasimorph</c>.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    Task<RunningProcessInfo?> FindRunningGameAsync(
        IReadOnlyCollection<string> gameNames,
        CancellationToken cancellationToken);
}