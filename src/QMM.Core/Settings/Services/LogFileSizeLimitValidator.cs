using System.Globalization;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Log file size limit: 1 MB to 1 GB.
/// </summary>
public sealed class LogFileSizeLimitValidator : SettingValidatorBase
{
    /// <summary>
    /// 1 MB.
    /// </summary>
    public const long Minimum = 1024 * 1024;

    /// <summary>
    /// 1 GB.
    /// </summary>
    public const long Maximum = 1024 * 1024 * 1024;

    public LogFileSizeLimitValidator(ISettingsCatalog catalog)
        : base(catalog)
    {
    }

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.LogFileSizeLimitBytes;

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var bytes = settings.LogFileSizeLimitBytes;
        return bytes is >= Minimum and <= Maximum
            ? Valid()
            : Invalid(string.Create(
                CultureInfo.InvariantCulture,
                $"{bytes} bytes is outside 1 MB to 1 GB ({Minimum} to {Maximum} bytes)"));
    }
}