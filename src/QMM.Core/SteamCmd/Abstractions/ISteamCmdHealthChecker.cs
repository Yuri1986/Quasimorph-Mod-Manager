using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Checks that the SteamCMD in a folder can actually run, not only that its files exist: a SteamCMD copied from
/// elsewhere, a damaged self-update, or 32-bit libraries removed since the install all show up here.
/// </summary>
public interface ISteamCmdHealthChecker
{
    /// <summary>
    /// Runs the SteamCMD in <paramref name="folder" /> with <c>+quit</c> (which also lets it update itself).
    /// </summary>
    /// <param name="folder">The SteamCMD folder (absolute).</param>
    /// <param name="cancellationToken">Kills SteamCMD.</param>
    /// <returns>Success, or the problem in words the user can act on.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<SteamCmdCheckResult> CheckAsync(string folder, CancellationToken cancellationToken);
}