using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// Settings for driving SteamCMD. The defaults are the production values.
/// </summary>
public sealed record SteamCmdOptions
{
    /// <summary>
    /// The fewest retries after Steam answered "Busy" (the <c>SteamCmdBusyRetries</c> setting): none.
    /// </summary>
    public const int MinimumBusyRetries = 0;

    /// <summary>
    /// The most retries after Steam answered "Busy" (the <c>SteamCmdBusyRetries</c> setting).
    /// </summary>
    public const int MaximumBusyRetries = 5;

    /// <summary>
    /// The Steam app whose Workshop items are downloaded (Quasimorph).
    /// </summary>
    public uint AppId { get; init; } = WorkshopApiOptions.QuasimorphAppId;

    /// <summary>
    /// How long downloading the SteamCMD archive may take.
    /// </summary>
    public TimeSpan ArchiveDownloadTimeout { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The most Workshop items one SteamCMD run downloads. Larger downloads are split into runs of this size, which
    /// keeps the command line far below Windows' 32,767-character limit (about 43 characters per item) and each
    /// SteamCMD session short.
    /// </summary>
    public int MaxItemsPerRun { get; init; } = 30;

    /// <summary>
    /// How much older than the run's start a file in an item's download folder may look and still count as written by
    /// that run (coarse file system timestamps).
    /// </summary>
    public TimeSpan DownloadFolderTimeTolerance { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>
    /// The pause before downloading an item again that Steam answered with "Busy" (a temporary state on Steam's side,
    /// which an immediate second run often hits again). A negative value counts as zero.
    /// </summary>
    public TimeSpan BusyRetryDelay { get; init; } = TimeSpan.FromSeconds(15);
}