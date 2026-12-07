using QMM.Core.GameDetection.Models;

namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// Settings for the Steam Web API client. The defaults are the production values.
/// </summary>
public sealed record WorkshopApiOptions
{
    /// <summary>
    /// Quasimorph's Steam app ID; items for any other app are rejected.
    /// </summary>
    public const uint QuasimorphAppId = QuasimorphGame.SteamAppId;

    /// <summary>
    /// The Steam Web API root.
    /// </summary>
    public Uri BaseAddress { get; init; } = new("https://api.steampowered.com/");

    /// <summary>
    /// The app ID every item must belong to.
    /// </summary>
    public uint AppId { get; init; } = QuasimorphAppId;

    /// <summary>
    /// The most IDs sent in one call (Steam's limit is 100).
    /// </summary>
    public int MaxBatchSize { get; init; } = 100;

    /// <summary>
    /// How long one attempt may take before it counts as timed out.
    /// </summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The wait before the single retry.
    /// </summary>
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(1);
}