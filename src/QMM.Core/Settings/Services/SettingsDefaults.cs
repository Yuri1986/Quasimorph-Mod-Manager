using QMM.Core.AppData.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// The defaults from the spec's settings table. The SteamCMD and log folders lie in <c>&lt;AppData&gt;</c>.
/// </summary>
public sealed class SettingsDefaults : ISettingsDefaults
{
    /// <summary>
    /// The Quasimorph Workshop hub.
    /// </summary>
    public const string WorkshopHubUrl = "https://steamcommunity.com/app/2059170/workshop/";

    /// <summary>
    /// The list of every Quasimorph Workshop item, the default Workshop browser start page (and Home).
    /// </summary>
    public const string WorkshopBrowseUrl = "https://steamcommunity.com/workshop/browse/?appid=2059170";

    /// <summary>
    /// 10 MB.
    /// </summary>
    public const long LogFileSizeLimitBytes = 10 * 1024 * 1024;

    /// <summary>
    /// Two weeks.
    /// </summary>
    public const int LogRetentionDays = 14;

    /// <summary>
    /// One more download of an item Steam answered with "Busy".
    /// </summary>
    public const int SteamCmdBusyRetries = 1;

    private readonly IAppDataPaths _paths;

    public SettingsDefaults(IAppDataPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        _paths = paths;
    }

    /// <inheritdoc />
    public SettingsFile Create() => new()
    {
        SteamCmdFolder = _paths.SteamCmdFolder,
        SteamCmdBusyRetries = SteamCmdBusyRetries,
        GameProcessNames = ["Quasimorph.exe", "Quasimorph"],
        ModFolderNaming = ModFolderNaming.IdAndTitle,
        CheckQmmUpdatesOnStartup = true,
        CheckModUpdatesOnStartup = true,
        QmmUpdateChannel = QmmUpdateChannel.Stable,
        WorkshopStartPage = WorkshopBrowseUrl,
        Theme = ThemeSetting.System,
        Accent = AccentSetting.Orange,
        LogFolder = _paths.LogsFolder,
        LogFileSizeLimitBytes = LogFileSizeLimitBytes,
        LogRetentionDays = LogRetentionDays,
        LogLevel = LogLevelSetting.Information,
    };
}