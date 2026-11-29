using QMM.Core.GameDetection.Models;

namespace QMM.Platform.Shared.GameDetection.Models;

/// <summary>
/// One place a locator looks in, such as a registry key or a launcher's config file.
/// </summary>
/// <param name="Name">The name used in the warning when the source fails.</param>
/// <param name="FindAsync">Returns the proposed folders. They need not exist; the locator filters them.</param>
public sealed record CandidateSource(
    string Name,
    Func<CancellationToken, Task<IEnumerable<DetectedFolder>>> FindAsync);