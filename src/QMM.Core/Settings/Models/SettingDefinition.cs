namespace QMM.Core.Settings.Models;

/// <summary>
/// One entry of the settings catalogue: what every part of QMM needs to know about a setting by its key.
/// </summary>
/// <param name="Key">The setting.</param>
/// <param name="DisplayName">The name the user sees, for example "Mods folder". Validation reasons start with it.</param>
/// <param name="FormatValue">The setting's effective value as text for the startup log, or <see langword="null" /> for
/// a setting kept outside <see cref="QmmSettings" /> (the GitHub token, which is logged only as set or not set).</param>
public sealed record SettingDefinition(SettingKey Key, string DisplayName, Func<QmmSettings, string>? FormatValue);