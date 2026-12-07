using System.Globalization;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Retries after Steam answered "Busy": <see cref="SteamCmdOptions.MinimumBusyRetries" /> (off) to
/// <see cref="SteamCmdOptions.MaximumBusyRetries" />.
/// </summary>
public sealed class SteamCmdBusyRetriesValidator : SettingValidatorBase
{
    public SteamCmdBusyRetriesValidator(ISettingsCatalog catalog)
        : base(catalog)
    {
    }

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.SteamCmdBusyRetries;

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var retries = settings.SteamCmdBusyRetries;
        const int minimum = SteamCmdOptions.MinimumBusyRetries;
        const int maximum = SteamCmdOptions.MaximumBusyRetries;
        return retries is >= minimum and <= maximum
            ? Valid()
            : Invalid(string.Create(CultureInfo.InvariantCulture, $"{retries} is outside {minimum} to {maximum}"));
    }
}