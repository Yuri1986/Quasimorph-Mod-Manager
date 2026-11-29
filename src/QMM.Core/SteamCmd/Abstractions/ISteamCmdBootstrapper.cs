using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Installs QMM's own SteamCMD: downloads and extracts Valve's archive, marks it executable and runs
/// <c>steamcmd +quit</c> once so it updates itself.
/// </summary>
public interface ISteamCmdBootstrapper
{
    /// <summary>
    /// Installs SteamCMD into <paramref name="folder" />, creating the folder when needed.
    /// </summary>
    /// <param name="folder">The SteamCMD folder (absolute).</param>
    /// <param name="progress">Receives the current stage and how far it is.</param>
    /// <param name="cancellationToken">Stops the download, or kills SteamCMD during its update.</param>
    /// <returns>Success, or the problem in words the user can act on.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<SteamCmdBootstrapResult> BootstrapAsync(
        string folder,
        IProgress<SteamCmdBootstrapProgress>? progress,
        CancellationToken cancellationToken);
}