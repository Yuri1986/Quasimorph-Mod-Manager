using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Accent colour: one of the six named colours.
/// </summary>
public sealed class AccentValidator : SettingValidatorBase
{
    /// <inheritdoc />
    public override SettingKey Key => SettingKey.Accent;

    /// <inheritdoc />
    public override string DisplayName => "Accent colour";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return Enum.IsDefined(settings.Accent)
            ? Valid()
            : Invalid($"{settings.Accent} isn't Orange, Red, Green, Teal, Blue or Purple");
    }
}