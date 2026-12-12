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
            new(SettingKey.GameFolder, "Game folder", s => s.GameFolder ?? string.Empty),
            new(SettingKey.ModsFolder, "Mods folder", s => s.ModsFolder ?? string.Empty),
            new(SettingKey.GameDataFolder, "Game data folder", s => s.GameDataFolder ?? string.Empty),
            new(SettingKey.SteamCmdFolder, "SteamCMD folder", s => s.SteamCmdFolder ?? string.Empty),
            new(SettingKey.SteamCmdBusyRetries, "Retries when Steam is busy", s => Format(s.SteamCmdBusyRetries)),
            new(SettingKey.GameProcessNames, "Game process names", s => string.Join(", ", s.GameProcessNames)),
            new(SettingKey.LaunchCommand, "Launch command", s => s.LaunchCommand ?? string.Empty),
            new(SettingKey.ModFolderNaming, "Mod folder naming", s => s.ModFolderNaming.ToString()),
            new(SettingKey.GitHubToken, "GitHub token", null),
            new(SettingKey.CheckQmmUpdatesOnStartup, "Check for QMM updates on startup", s => Format(s.CheckQmmUpdatesOnStartup)),
            new(SettingKey.CheckModUpdatesOnStartup, "Check for mod updates on startup", s => Format(s.CheckModUpdatesOnStartup)),
            new(SettingKey.QmmUpdateChannel, "QMM update channel", s => s.QmmUpdateChannel.ToString()),
            new(SettingKey.WorkshopStartPage, "Workshop browser start page", s => s.WorkshopStartPage ?? string.Empty),
            new(SettingKey.Theme, "Theme", s => s.Theme.ToString()),
            new(SettingKey.Accent, "Accent colour", s => s.Accent.ToString()),
            new(SettingKey.LogFolder, "Log folder", s => s.LogFolder ?? string.Empty),
            new(SettingKey.LogFileSizeLimitBytes, "Log file size limit (kB)", s => Format(s.LogFileSizeLimitBytes)),
            new(SettingKey.LogRetentionDays, "Log retention", s => Format(s.LogRetentionDays)),
            new(SettingKey.LogLevel, "Log level", s => s.LogLevel.ToString()),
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