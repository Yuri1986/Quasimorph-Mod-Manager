using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// The validator of a setting the spec gives no rule (switches, the optional launch command and
/// GitHub token): always valid.
/// </summary>
/// <param name="key">The setting.</param>
public sealed class NoRuleSettingValidator(SettingKey key) : ISettingValidator
{
    /// <inheritdoc />
    public SettingKey Key { get; } = key;

    /// <inheritdoc />
    public SettingValidationResult Validate(QmmSettings settings) => new(Key, true, null, null);
}