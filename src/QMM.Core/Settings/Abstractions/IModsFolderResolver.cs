using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// Works out the effective mods folder.
/// </summary>
public interface IModsFolderResolver
{
    /// <summary>
    /// Returns the Mods folder setting when set; otherwise the game folder's <c>mods</c> subfolder, matched
    /// case-insensitively (<c>&lt;game&gt;/mods</c> when none exists yet); <see langword="null" /> when neither
    /// folder is set.
    /// </summary>
    string? Resolve(QmmSettings settings);
}