using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// QMM update channel: Stable, ReleaseCandidate or Developer.
/// </summary>
public sealed class QmmUpdateChannelValidator : SettingValidatorBase
{
    /// <inheritdoc />
    public override SettingKey Key => SettingKey.QmmUpdateChannel;

    /// <inheritdoc />
    public override string DisplayName => "QMM update channel";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return Enum.IsDefined(settings.QmmUpdateChannel)
            ? Valid()
            : Invalid($"{settings.QmmUpdateChannel} isn't Stable, ReleaseCandidate or Developer");
    }
}