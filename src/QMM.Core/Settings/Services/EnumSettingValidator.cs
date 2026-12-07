using QMM.Core.Settings.Abstractions;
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
    /// <param name="selector">Reads the setting's value.</param>
    /// <param name="catalog">Names the setting.</param>
    public EnumSettingValidator(SettingKey key, Func<QmmSettings, TEnum> selector, ISettingsCatalog catalog)
        : base(catalog)
    {
        ArgumentNullException.ThrowIfNull(selector);
        Key = key;
        _selector = selector;
        var names = Enum.GetNames<TEnum>();
        _allowedValues = names.Length == 1 ? names[0] : $"{string.Join(", ", names[..^1])} or {names[^1]}";
    }

    /// <inheritdoc />
    public override SettingKey Key { get; }

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var value = _selector(settings);
        return Enum.IsDefined(value) ? Valid() : Invalid($"{value} isn't {_allowedValues}");
    }
}