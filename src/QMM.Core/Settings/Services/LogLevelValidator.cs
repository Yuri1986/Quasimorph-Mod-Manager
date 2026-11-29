using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Log level: Debug, Information, Warning or Error.
/// </summary>
public sealed class LogLevelValidator : SettingValidatorBase
{
    /// <inheritdoc />
    public override SettingKey Key => SettingKey.LogLevel;

    /// <inheritdoc />
    protected override string DisplayName => "Log level";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return Enum.IsDefined(settings.LogLevel)
            ? Valid()
            : Invalid($"{settings.LogLevel} isn't Debug, Information, Warning or Error");
    }
}