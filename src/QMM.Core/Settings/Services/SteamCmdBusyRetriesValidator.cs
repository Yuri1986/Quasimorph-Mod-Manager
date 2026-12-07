using System.Globalization;

using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Retries after Steam answered "Busy": 0 (off) to 5.
/// </summary>
public sealed class SteamCmdBusyRetriesValidator : SettingValidatorBase
{
    /// <summary>
    /// No retry.
    /// </summary>
    public const int Minimum = 0;

    /// <summary>
    /// The most retries.
    /// </summary>
    public const int Maximum = 5;

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.SteamCmdBusyRetries;

    /// <inheritdoc />
    public override string DisplayName => "Retries when Steam is busy";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var retries = settings.SteamCmdBusyRetries;
        return retries is >= Minimum and <= Maximum
            ? Valid()
            : Invalid(string.Create(CultureInfo.InvariantCulture, $"{retries} is outside {Minimum} to {Maximum}"));
    }
}