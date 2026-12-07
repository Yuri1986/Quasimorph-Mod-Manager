namespace QMM.Core.Settings.Models;

/// <summary>
/// The effective settings: compiled-in defaults, overridden by <c>&lt;AppData&gt;/settings.json</c>, then by
/// <c>QMM_</c> environment variables, then by <c>--Name=value</c> command-line arguments. Read it through
/// <c>IOptionsMonitor&lt;QmmSettings&gt;</c>; values may be invalid, so check them with the validators. The GitHub
/// token isn't here (see <see cref="SettingKey.GitHubToken" />).
/// </summary>
public sealed class QmmSettings
{
    /// <summary>
    /// The game folder, or empty when not set.
    /// </summary>
    public string? GameFolder { get; set; }

    /// <summary>
    /// The mods folder override. Empty means derived from the game folder (<c>&lt;game&gt;/mods</c>).
    /// </summary>
    public string? ModsFolder { get; set; }

    /// <summary>
    /// The folder holding <c>modprefs.json</c> and <c>Player.log</c>, or empty when not set.
    /// </summary>
    public string? GameDataFolder { get; set; }

    /// <summary>
    /// QMM's own SteamCMD folder.
    /// </summary>
    public string? SteamCmdFolder { get; set; }

    /// <summary>
    /// How many times a Workshop item that Steam answered with "Busy" is downloaded again, after a pause. 0 turns the
    /// retry off.
    /// </summary>
    public int SteamCmdBusyRetries { get; set; }

    /// <summary>
    /// The process names the "game running" guard looks for.
    /// </summary>
    public IReadOnlyList<string> GameProcessNames { get; set; } = [];

    /// <summary>
    /// The command "Launch game" runs. Empty means the game executable on Windows, or the native build on Linux.
    /// </summary>
    public string? LaunchCommand { get; set; }

    /// <summary>
    /// How new installs name their folder.
    /// </summary>
    public ModFolderNaming ModFolderNaming { get; set; }

    /// <summary>
    /// Check for a newer QMM at startup.
    /// </summary>
    public bool CheckQmmUpdatesOnStartup { get; set; }

    /// <summary>
    /// Check for mod updates at startup.
    /// </summary>
    public bool CheckModUpdatesOnStartup { get; set; }

    /// <summary>
    /// Which QMM releases count as updates. A copy that is itself a release candidate or developer build uses at least
    /// its own channel (<c>IUpdateChannelPolicy</c>).
    /// </summary>
    public QmmUpdateChannel QmmUpdateChannel { get; set; }

    /// <summary>
    /// The page the Workshop browser opens first.
    /// </summary>
    public string? WorkshopStartPage { get; set; }

    /// <summary>
    /// Light, dark, or following the operating system.
    /// </summary>
    public ThemeSetting Theme { get; set; }

    /// <summary>
    /// The accent colour.
    /// </summary>
    public AccentSetting Accent { get; set; }

    /// <summary>
    /// Where log files go.
    /// </summary>
    public string? LogFolder { get; set; }

    /// <summary>
    /// The size at which a log file is continued in the next one.
    /// </summary>
    public long LogFileSizeLimitBytes { get; set; }

    /// <summary>
    /// How long log files are kept.
    /// </summary>
    public int LogRetentionDays { get; set; }

    /// <summary>
    /// The minimum level written to the log.
    /// </summary>
    public LogLevelSetting LogLevel { get; set; }

    /// <summary>
    /// A copy that shares nothing changeable with this instance (the process-name list is copied too).
    /// </summary>
    public QmmSettings Clone() => new()
    {
        GameFolder = GameFolder,
        ModsFolder = ModsFolder,
        GameDataFolder = GameDataFolder,
        SteamCmdFolder = SteamCmdFolder,
        SteamCmdBusyRetries = SteamCmdBusyRetries,
        GameProcessNames = [.. GameProcessNames],
        LaunchCommand = LaunchCommand,
        ModFolderNaming = ModFolderNaming,
        CheckQmmUpdatesOnStartup = CheckQmmUpdatesOnStartup,
        CheckModUpdatesOnStartup = CheckModUpdatesOnStartup,
        QmmUpdateChannel = QmmUpdateChannel,
        WorkshopStartPage = WorkshopStartPage,
        Theme = Theme,
        Accent = Accent,
        LogFolder = LogFolder,
        LogFileSizeLimitBytes = LogFileSizeLimitBytes,
        LogRetentionDays = LogRetentionDays,
        LogLevel = LogLevel,
    };
}