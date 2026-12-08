using System.Globalization;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Log file size limit: 1 MB to 1 GB. Stored in bytes (<c>logFileSizeLimitBytes</c>), shown in kB (#137).
/// </summary>
public sealed class LogFileSizeLimitValidator : SettingValidatorBase
{
    /// <summary>
    /// 1 MB.
    /// </summary>
    public const long Minimum = 1024 * 1024;

    /// <summary>
    /// The unit the setting is shown and typed in: 1 kB is 1024 bytes.
    /// </summary>
    public const long BytesPerKilobyte = 1024;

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
        if (bytes is >= Minimum and <= Maximum)
        {
            return Valid();
        }

        // A value from settings.json or an override may not be whole kB; say exactly what it is then.
        var size = bytes % BytesPerKilobyte == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{bytes / BytesPerKilobyte} kB")
            : string.Create(CultureInfo.InvariantCulture, $"{bytes} bytes");
        return Invalid(string.Create(
            CultureInfo.InvariantCulture,
            $"{size} is outside 1 MB to 1 GB ({Minimum / BytesPerKilobyte} to {Maximum / BytesPerKilobyte} kB)"));
    }
}