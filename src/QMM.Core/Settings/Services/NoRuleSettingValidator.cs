using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// The validator of a setting the spec gives no rule (switches, the optional launch command and
/// GitHub token): always valid.
/// </summary>
public sealed class NoRuleSettingValidator : ISettingValidator
{
    /// <summary>Creates the service.</summary>
    /// <param name="key">The setting.</param>
    public NoRuleSettingValidator(SettingKey key)
    {
        Key = key;
    }

    /// <inheritdoc />
    public SettingKey Key { get; }

    /// <inheritdoc />
    public SettingValidationResult Validate(QmmSettings settings) => new(Key, true, null, null);
}