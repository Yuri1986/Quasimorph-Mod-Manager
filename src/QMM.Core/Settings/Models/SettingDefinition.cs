namespace QMM.Core.Settings.Models;

/// <summary>
/// One entry of the settings catalogue: what every part of QMM needs to know about a setting by its key. Created by
/// <see cref="InSettings" /> or <see cref="InGitHubTokenStore" />, so <see cref="FormatValue" /> is set exactly for a
/// setting kept in <see cref="QmmSettings" />.
/// </summary>
public sealed record SettingDefinition
{
    private SettingDefinition(SettingKey key, string displayName, SettingStorage storage, Func<QmmSettings, string>? formatValue)
    {
        Key = key;
        DisplayName = displayName;
        Storage = storage;
        FormatValue = formatValue;
    }

    /// <summary>
    /// The setting.
    /// </summary>
    public SettingKey Key { get; }

    /// <summary>
    /// The name the user sees, for example "Mods folder". Validation reasons start with it.
    /// </summary>
    public string DisplayName { get; }

    /// <summary>
    /// Where the value is kept.
    /// </summary>
    public SettingStorage Storage { get; }

    /// <summary>
    /// The setting's effective value as text for the startup log; <see langword="null" /> unless
    /// <see cref="Storage" /> is <see cref="SettingStorage.Settings" />.
    /// </summary>
    public Func<QmmSettings, string>? FormatValue { get; }

    /// <summary>
    /// A setting kept in <see cref="QmmSettings" />, whose value <paramref name="formatValue" /> gives as text.
    /// </summary>
    public static SettingDefinition InSettings(SettingKey key, string displayName, Func<QmmSettings, string> formatValue)
    {
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentNullException.ThrowIfNull(formatValue);
        return new SettingDefinition(key, displayName, SettingStorage.Settings, formatValue);
    }

    /// <summary>
    /// The GitHub token, kept in its protected storage outside <see cref="QmmSettings" />.
    /// </summary>
    public static SettingDefinition InGitHubTokenStore(SettingKey key, string displayName)
    {
        ArgumentNullException.ThrowIfNull(displayName);
        return new SettingDefinition(key, displayName, SettingStorage.GitHubTokenStore, null);
    }
}