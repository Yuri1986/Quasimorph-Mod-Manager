using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// The "create it" action offered for a missing folder (<see cref="SettingValidationResult.CreatableFolder" />).
/// </summary>
public interface IMissingFolderCreator
{
    /// <summary>
    /// Validates <paramref name="key" />, creates its folder when the result offers that, and validates again.
    /// </summary>
    /// <returns>The final result; when creating fails, an invalid result that says why.</returns>
    SettingValidationResult CreateFolder(SettingKey key);
}