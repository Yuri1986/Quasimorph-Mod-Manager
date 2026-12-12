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
    /// folder is set. Never throws for a game folder that can't be listed; that gives <c>&lt;game&gt;/mods</c>.
    /// </summary>
    string? Resolve(QmmSettings settings);

    /// <summary>
    /// Returns the mods folder as <see cref="Resolve" /> does, when it is set and exists.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">Neither folder is set, or the mods folder doesn't exist.</exception>
    string ResolveExisting(QmmSettings settings);
}