using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// The validator of a setting the spec gives no rule (switches, the optional launch command and
/// GitHub token): always valid.
/// </summary>
/// <param name="key">The setting.</param>
/// <param name="displayName">The name the user sees, for example "Launch command".</param>
public sealed class NoRuleSettingValidator(SettingKey key, string displayName) : ISettingValidator
{
    /// <inheritdoc />
    public SettingKey Key { get; } = key;

    /// <inheritdoc />
    public string DisplayName { get; } = displayName;

    /// <inheritdoc />
    public SettingValidationResult Validate(QmmSettings settings) => new(Key, true, null, null);
}