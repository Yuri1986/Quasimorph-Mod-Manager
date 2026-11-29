using QMM.Core.GameDetection.Abstractions;
using QMM.Core.GameDetection.Models;

namespace QMM.Tests.Common.GameDetection.Services;

/// <summary>
/// A game or game data locator that returns <see cref="Candidates" /> and counts its calls.
/// </summary>
public sealed class FakeFolderLocator : IGameLocator, IGameDataLocator
{
    /// <summary>
    /// What the next detection returns.
    /// </summary>
    public IReadOnlyList<DetectedFolder> Candidates { get; set; } = [];

    /// <summary>
    /// How often detection ran.
    /// </summary>
    public int CallCount { get; private set; }

    /// <inheritdoc cref="IGameLocator.FindAsync" />
    public Task<IReadOnlyList<DetectedFolder>> FindAsync(CancellationToken cancellationToken = default)
    {
        CallCount++;
        return Task.FromResult(Candidates);
    }
}