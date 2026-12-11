using System.Text.Json;
using System.Text.Json.Serialization;

namespace QMM.Core.Settings.Models;

/// <summary>
/// The content of <c>&lt;AppData&gt;/settings.json</c>. Every setting is optional: <see langword="null" /> means "not
/// set here", so the compiled-in default applies. Keys QMM doesn't know are kept in
/// <see cref="AdditionalProperties" /> and written back on save.
/// </summary>
public sealed record SettingsFile
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? GameFolder { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ModsFolder { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? GameDataFolder { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SteamCmdFolder { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? SteamCmdBusyRetries { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? GameProcessNames { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LaunchCommand { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(JsonStringEnumConverter<ModFolderNaming>))]
    public ModFolderNaming? ModFolderNaming { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? CheckQmmUpdatesOnStartup { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? CheckModUpdatesOnStartup { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(JsonStringEnumConverter<QmmUpdateChannel>))]
    public QmmUpdateChannel? QmmUpdateChannel { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? WorkshopStartPage { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(JsonStringEnumConverter<ThemeSetting>))]
    public ThemeSetting? Theme { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(JsonStringEnumConverter<AccentSetting>))]
    public AccentSetting? Accent { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LogFolder { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? LogFileSizeLimitBytes { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? LogRetentionDays { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(JsonStringEnumConverter<LogLevelSetting>))]
    public LogLevelSetting? LogLevel { get; init; }

    /// <summary>
    /// Whether the user has confirmed the one-time trust notice shown before the first archive or GitHub install. Not a
    /// setting: it isn't in the Settings window or <c>QmmSettings</c>.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? TrustNoticeAcknowledged { get; init; }

    /// <summary>
    /// The main window's pane sizes. Not a setting: it isn't in the Settings window or <c>QmmSettings</c>.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PaneLayout? PaneLayout { get; init; }

    /// <summary>
    /// How the Inactive list is sorted. Not a setting: it isn't in the Settings window or <c>QmmSettings</c>.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public InactiveListSort? InactiveSort { get; init; }

    /// <summary>
    /// Keys of the file that QMM doesn't know (written by a newer QMM, or by hand). Never used as settings.
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}