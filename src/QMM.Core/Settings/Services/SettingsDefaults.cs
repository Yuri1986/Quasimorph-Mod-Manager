using QMM.Core.AppData.Abstractions;
using QMM.Core.GameDetection.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// The defaults from the spec's settings table (the fixed values in <see cref="SettingDefaultValues" />). The SteamCMD and log folders lie in <c>&lt;AppData&gt;</c>.
/// </summary>
public sealed class SettingsDefaults : ISettingsDefaults
{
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
        SteamCmdBusyRetries = SettingDefaultValues.SteamCmdBusyRetries,
        GameProcessNames = [QuasimorphGame.WindowsExecutable, QuasimorphGame.Name],
        ModFolderNaming = ModFolderNaming.IdAndTitle,
        CheckQmmUpdatesOnStartup = true,
        CheckModUpdatesOnStartup = true,
        QmmUpdateChannel = QmmUpdateChannel.Stable,
        WorkshopStartPage = SettingDefaultValues.WorkshopBrowseUrl,
        Theme = ThemeSetting.System,
        Accent = AccentSetting.Orange,
        LogFolder = _paths.LogsFolder,
        LogFileSizeLimitBytes = SettingDefaultValues.LogFileSizeLimitBytes,
        LogRetentionDays = SettingDefaultValues.LogRetentionDays,
        LogLevel = LogLevelSetting.Information,
    };
}