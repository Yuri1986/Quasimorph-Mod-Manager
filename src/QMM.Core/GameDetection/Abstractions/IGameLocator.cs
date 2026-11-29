using QMM.Core.GameDetection.Models;

namespace QMM.Core.GameDetection.Abstractions;

/// <summary>
/// Finds candidate game folders. One implementation per OS in QMM.Platform.
/// </summary>
public interface IGameLocator
{
    /// <summary>
    /// Returns the existing folders that may hold the game, most reliable source first, without duplicates. A source
    /// that fails is logged as a warning and contributes no candidates; this method doesn't throw for it.
    /// </summary>
    Task<IReadOnlyList<DetectedFolder>> FindAsync(CancellationToken cancellationToken = default);
}