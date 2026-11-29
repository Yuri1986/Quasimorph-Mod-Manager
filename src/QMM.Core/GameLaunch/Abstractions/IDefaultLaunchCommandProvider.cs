using QMM.Core.Processes.Models;

namespace QMM.Core.GameLaunch.Abstractions;

/// <summary>
/// How the game is started on this OS when the <b>Launch command</b> setting is empty. One implementation per OS.
/// </summary>
public interface IDefaultLaunchCommandProvider
{
    /// <summary>
    /// The command that runs the game in <paramref name="gameFolder" />.
    /// </summary>
    /// <returns>The command, or <see langword="null" /> when this OS can't run the game folder's build directly (for
    /// example a Windows build on Linux, which needs Wine or a launcher).</returns>
    ProcessRequest? Create(string gameFolder);
}