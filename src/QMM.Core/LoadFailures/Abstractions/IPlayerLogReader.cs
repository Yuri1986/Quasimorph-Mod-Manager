using QMM.Core.LoadFailures.Models;

namespace QMM.Core.LoadFailures.Abstractions;

/// <summary>
/// Reads the load failures from <c>Player.log</c> in the Game data folder.
/// </summary>
public interface IPlayerLogReader
{
    /// <summary>
    /// Reads and parses <c>Player.log</c>.
    /// </summary>
    /// <returns><see langword="null" /> when the Game data folder isn't set or holds no <c>Player.log</c>.</returns>
    /// <exception cref="IOException">The file exists but can't be read.</exception>
    Task<PlayerLogReport?> ReadAsync(CancellationToken cancellationToken = default);
}