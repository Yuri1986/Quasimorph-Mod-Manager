using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// The one list of settings: for each <see cref="SettingKey" /> its display name and how its value is described. The
/// validators and the startup log read it, so a new setting is named in one place.
/// </summary>
public interface ISettingsCatalog
{
    /// <summary>
    /// Every setting, one entry per <see cref="SettingKey" />, in the order of the enum.
    /// </summary>
    IReadOnlyList<SettingDefinition> All { get; }

    /// <summary>
    /// The entry of <paramref name="key" />.
    /// </summary>
    SettingDefinition Get(SettingKey key);
}