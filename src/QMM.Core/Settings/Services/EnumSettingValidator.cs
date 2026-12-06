using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// The validator of a setting that holds an enum value: valid when the value is one of the enum's names. The reason
/// lists the names in declaration order, for example "7 isn't Debug, Information, Warning or Error".
/// </summary>
/// <typeparam name="TEnum">The setting's enum.</typeparam>
public sealed class EnumSettingValidator<TEnum> : SettingValidatorBase
    where TEnum : struct, Enum
{
    private readonly Func<QmmSettings, TEnum> _selector;
    private readonly string _allowedValues;

    /// <summary>
    /// Creates the validator.
    /// </summary>
    /// <param name="key">The setting.</param>
    /// <param name="displayName">The name the user sees, for example "Log level".</param>
    /// <param name="selector">Reads the setting's value.</param>
    public EnumSettingValidator(SettingKey key, string displayName, Func<QmmSettings, TEnum> selector)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(selector);
        Key = key;
        DisplayName = displayName;
        _selector = selector;
        var names = Enum.GetNames<TEnum>();
        _allowedValues = names.Length == 1 ? names[0] : $"{string.Join(", ", names[..^1])} or {names[^1]}";
    }

    /// <inheritdoc />
    public override SettingKey Key { get; }

    /// <inheritdoc />
    public override string DisplayName { get; }

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var value = _selector(settings);
        return Enum.IsDefined(value) ? Valid() : Invalid($"{value} isn't {_allowedValues}");
    }
}