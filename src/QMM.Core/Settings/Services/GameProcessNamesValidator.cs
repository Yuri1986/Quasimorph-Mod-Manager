using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Game process names: at least one, and no empty names.
/// </summary>
public sealed class GameProcessNamesValidator : SettingValidatorBase
{
    public GameProcessNamesValidator(ISettingsCatalog catalog)
        : base(catalog)
    {
    }

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.GameProcessNames;

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var names = settings.GameProcessNames;
        return names is null || names.Count == 0
            ? Invalid("not set")
            : names.Any(string.IsNullOrWhiteSpace) ? Invalid("contains an empty name") : Valid();
    }
}