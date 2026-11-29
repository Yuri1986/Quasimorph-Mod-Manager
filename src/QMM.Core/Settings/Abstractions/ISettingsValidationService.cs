using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// Validates settings by key, for the operation guard, the banner and the settings UI.
/// </summary>
public interface ISettingsValidationService
{
    /// <summary>
    /// Validates <paramref name="keys" /> (every setting when none are given) against the current settings.
    /// </summary>
    /// <returns>One result per distinct key, in the order given.</returns>
    IReadOnlyList<SettingValidationResult> Validate(params SettingKey[] keys);

    /// <summary>
    /// Validates <paramref name="keys" /> (every setting when none are given) against <paramref name="settings" />,
    /// for values that aren't saved yet.
    /// </summary>
    /// <returns>One result per distinct key, in the order given.</returns>
    IReadOnlyList<SettingValidationResult> Validate(QmmSettings settings, params SettingKey[] keys);

    /// <summary>
    /// The name the user sees for <paramref name="key" />, for example "Mods folder".
    /// </summary>
    string GetDisplayName(SettingKey key);
}