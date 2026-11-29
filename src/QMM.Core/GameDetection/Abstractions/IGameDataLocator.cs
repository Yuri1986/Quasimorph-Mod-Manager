using QMM.Core.GameDetection.Models;

namespace QMM.Core.GameDetection.Abstractions;

/// <summary>
/// Finds candidate game data folders (the folder with <c>modprefs.json</c> and <c>Player.log</c>). One
/// implementation per OS in QMM.Platform.
/// </summary>
public interface IGameDataLocator
{
    /// <summary>
    /// Returns the existing folders that may be the game data folder, most reliable source first, without duplicates.
    /// A source that fails is logged as a warning and contributes no candidates; this method doesn't throw for it.
    /// </summary>
    Task<IReadOnlyList<DetectedFolder>> FindAsync(CancellationToken cancellationToken = default);
}