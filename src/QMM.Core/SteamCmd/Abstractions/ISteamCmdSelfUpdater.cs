using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Starts an installed SteamCMD with <c>+quit</c>, so it updates itself and proves that it can run.
/// </summary>
public interface ISteamCmdSelfUpdater
{
    /// <summary>
    /// Runs <c>steamcmd +quit</c> in <paramref name="folder" />, and once more when the first run doesn't exit with 0
    /// (<c>steamcmd.exe</c> exits with 7 after updating itself).
    /// </summary>
    /// <param name="folder">The SteamCMD folder.</param>
    /// <param name="cancellationToken">Kills SteamCMD.</param>
    /// <returns>The last run: its exit code, or the problem that kept SteamCMD from running.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<SteamCmdRunResult> UpdateAsync(string folder, CancellationToken cancellationToken);
}