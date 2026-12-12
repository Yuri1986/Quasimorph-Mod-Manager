using System.Globalization;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// <see cref="ISettingsCatalog" /> holding the table of settings. Singleton: the table is a value computed once (19
/// definitions with their delegates and a lookup), immutable, so sharing it is safe; every setting validator takes
/// one, so as a transient each resolve of the validation service would build it about 16 times.
/// </summary>
public sealed class SettingsCatalog : ISettingsCatalog
{
    private readonly Dictionary<SettingKey, SettingDefinition> _byKey;

    public SettingsCatalog()
    {
        All =
        [
            SettingDefinition.InSettings(SettingKey.GameFolder, "Game folder", s => s.GameFolder ?? string.Empty),
            SettingDefinition.InSettings(SettingKey.ModsFolder, "Mods folder", s => s.ModsFolder ?? string.Empty),
            SettingDefinition.InSettings(SettingKey.GameDataFolder, "Game data folder", s => s.GameDataFolder ?? string.Empty),
            SettingDefinition.InSettings(SettingKey.SteamCmdFolder, "SteamCMD folder", s => s.SteamCmdFolder ?? string.Empty),
            SettingDefinition.InSettings(SettingKey.SteamCmdBusyRetries, "Retries when Steam is busy", s => Format(s.SteamCmdBusyRetries)),
            SettingDefinition.InSettings(SettingKey.GameProcessNames, "Game process names", s => string.Join(", ", s.GameProcessNames)),
            SettingDefinition.InSettings(SettingKey.LaunchCommand, "Launch command", s => s.LaunchCommand ?? string.Empty),
            SettingDefinition.InSettings(SettingKey.ModFolderNaming, "Mod folder naming", s => s.ModFolderNaming.ToString()),
            SettingDefinition.InGitHubTokenStore(SettingKey.GitHubToken, "GitHub token"),
            SettingDefinition.InSettings(SettingKey.CheckQmmUpdatesOnStartup, "Check for QMM updates on startup", s => Format(s.CheckQmmUpdatesOnStartup)),
            SettingDefinition.InSettings(SettingKey.CheckModUpdatesOnStartup, "Check for mod updates on startup", s => Format(s.CheckModUpdatesOnStartup)),
            SettingDefinition.InSettings(SettingKey.QmmUpdateChannel, "QMM update channel", s => s.QmmUpdateChannel.ToString()),
            SettingDefinition.InSettings(SettingKey.WorkshopStartPage, "Workshop browser start page", s => s.WorkshopStartPage ?? string.Empty),
            SettingDefinition.InSettings(SettingKey.Theme, "Theme", s => s.Theme.ToString()),
            SettingDefinition.InSettings(SettingKey.Accent, "Accent colour", s => s.Accent.ToString()),
            SettingDefinition.InSettings(SettingKey.LogFolder, "Log folder", s => s.LogFolder ?? string.Empty),
            SettingDefinition.InSettings(SettingKey.LogFileSizeLimitBytes, "Log file size limit (kB)", s => Format(s.LogFileSizeLimitBytes)),
            SettingDefinition.InSettings(SettingKey.LogRetentionDays, "Log retention", s => Format(s.LogRetentionDays)),
            SettingDefinition.InSettings(SettingKey.LogLevel, "Log level", s => s.LogLevel.ToString()),
        ];
        _byKey = All.ToDictionary(definition => definition.Key);
    }

    /// <inheritdoc />
    public IReadOnlyList<SettingDefinition> All { get; }

    /// <inheritdoc />
    public SettingDefinition Get(SettingKey key) => _byKey[key];

    private static string Format(bool value) => value ? "true" : "false";

    private static string Format(long value) => value.ToString(CultureInfo.InvariantCulture);
}