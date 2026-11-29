using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Mod folder naming: one of the known schemes.
/// </summary>
public sealed class ModFolderNamingValidator : SettingValidatorBase
{
    /// <inheritdoc />
    public override SettingKey Key => SettingKey.ModFolderNaming;

    /// <inheritdoc />
    protected override string DisplayName => "Mod folder naming";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return Enum.IsDefined(settings.ModFolderNaming)
            ? Valid()
            : Invalid($"{settings.ModFolderNaming} isn't IdAndTitle or IdOnly");
    }
}