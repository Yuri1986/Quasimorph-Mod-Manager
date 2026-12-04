using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Theme: System, Dark or Light.
/// </summary>
public sealed class ThemeValidator : SettingValidatorBase
{
    /// <inheritdoc />
    public override SettingKey Key => SettingKey.Theme;

    /// <inheritdoc />
    public override string DisplayName => "Theme";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return Enum.IsDefined(settings.Theme)
            ? Valid()
            : Invalid($"{settings.Theme} isn't System, Dark or Light");
    }
}