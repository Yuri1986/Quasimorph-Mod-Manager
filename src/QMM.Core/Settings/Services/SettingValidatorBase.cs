using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Shared result helpers for the validators: every reason starts with the setting's display name.
/// </summary>
public abstract class SettingValidatorBase : ISettingValidator
{
    /// <inheritdoc />
    public abstract SettingKey Key { get; }

    /// <summary>
    /// The name the user sees, for example "Mods folder".
    /// </summary>
    protected abstract string DisplayName { get; }

    /// <inheritdoc />
    public abstract SettingValidationResult Validate(QmmSettings settings);

    /// <summary>
    /// A valid result.
    /// </summary>
    protected SettingValidationResult Valid() => new(Key, true, null, null);

    /// <summary>
    /// An invalid result whose reason is "<see cref="DisplayName" />: <paramref name="problem" />".
    /// </summary>
    protected SettingValidationResult Invalid(string problem, string? creatableFolder = null) =>
        new(Key, false, $"{DisplayName}: {problem}", creatableFolder);
}