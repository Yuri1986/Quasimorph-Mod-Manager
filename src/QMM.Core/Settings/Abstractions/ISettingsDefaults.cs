using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// The compiled-in defaults, the first settings layer.
/// </summary>
public interface ISettingsDefaults
{
    /// <summary>
    /// Returns the defaults. Settings without a default (game, mods and game data folders, launch command) are
    /// <see langword="null" />.
    /// </summary>
    SettingsFile Create();
}