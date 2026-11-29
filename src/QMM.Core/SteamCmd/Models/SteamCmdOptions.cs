using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// Settings for driving SteamCMD. The defaults are the production values.
/// </summary>
public sealed record SteamCmdOptions
{
    /// <summary>
    /// The Steam app whose Workshop items are downloaded (Quasimorph).
    /// </summary>
    public uint AppId { get; init; } = WorkshopApiOptions.QuasimorphAppId;

    /// <summary>
    /// How long downloading the SteamCMD archive may take.
    /// </summary>
    public TimeSpan ArchiveDownloadTimeout { get; init; } = TimeSpan.FromMinutes(5);
}