using System.Globalization;

using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Log retention: 1 to 365 days.
/// </summary>
public sealed class LogRetentionDaysValidator : SettingValidatorBase
{
    /// <summary>
    /// The shortest retention.
    /// </summary>
    public const int Minimum = 1;

    /// <summary>
    /// The longest retention.
    /// </summary>
    public const int Maximum = 365;

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.LogRetentionDays;

    /// <inheritdoc />
    protected override string DisplayName => "Log retention";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var days = settings.LogRetentionDays;
        return days is >= Minimum and <= Maximum
            ? Valid()
            : Invalid(string.Create(CultureInfo.InvariantCulture, $"{days} days is outside {Minimum} to {Maximum} days"));
    }
}