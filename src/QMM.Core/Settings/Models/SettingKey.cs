namespace QMM.Core.Settings.Models;

/// <summary>
/// One row of the spec's settings table. The names match the <see cref="QmmSettings" /> properties, which are also
/// the configuration keys (<c>QMM_LogLevel</c>, <c>--LogLevel=Debug</c>).
/// </summary>
public enum SettingKey
{
    GameFolder,
    ModsFolder,
    GameDataFolder,
    SteamCmdFolder,
    SteamCmdBusyRetries,
    GameProcessNames,
    LaunchCommand,
    ModFolderNaming,

    /// <summary>
    /// Reserved: the token is kept in protected storage (F17), never in <c>settings.json</c>.
    /// </summary>
    GitHubToken,
    CheckQmmUpdatesOnStartup,
    CheckModUpdatesOnStartup,
    QmmUpdateChannel,
    WorkshopStartPage,
    Theme,
    Accent,
    LogFolder,
    LogFileSizeLimitBytes,
    LogRetentionDays,
    LogLevel,
}