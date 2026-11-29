using QMM.Core.GameLaunch.Exceptions;

namespace QMM.Core.GameLaunch.Abstractions;

/// <summary>
/// Starts Quasimorph with the <b>Launch command</b> setting, or the platform's default when it is empty.
/// </summary>
public interface IGameLauncher
{
    /// <summary>
    /// Starts the game and completes once it has started (or has run briefly without failing). The game folder must be
    /// valid: callers go through the operation guard first.
    /// </summary>
    /// <exception cref="GameLaunchException">The game couldn't be started; the message says why.</exception>
    Task LaunchAsync(CancellationToken cancellationToken = default);
}