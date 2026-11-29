using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// Checks one setting. There is exactly one validator per <see cref="SettingKey" />.
/// </summary>
public interface ISettingValidator
{
    /// <summary>
    /// The setting this validator checks.
    /// </summary>
    SettingKey Key { get; }

    /// <summary>
    /// The name the user sees, for example "Mods folder".
    /// </summary>
    string DisplayName { get; }

    /// <summary>
    /// Checks the setting in <paramref name="settings" />. Never throws for a bad value.
    /// </summary>
    SettingValidationResult Validate(QmmSettings settings);
}