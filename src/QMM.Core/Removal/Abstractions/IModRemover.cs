using QMM.Core.Removal.Models;

namespace QMM.Core.Removal.Abstractions;

/// <summary>
/// Removes an installed mod (spec "Remove"): sends its folder to the trash, drops its state entry and removes its
/// <c>UniqueModName</c> from <c>Order</c> and <c>Disabled</c>. Shows nothing and doesn't run the operation guard; the
/// caller confirms and guards first.
/// </summary>
public interface IModRemover
{
    /// <summary>
    /// Removes the mod in <paramref name="folder" />. <c>modprefs.json</c> is left alone when the Game data folder
    /// isn't set (acceptance test 2), or when another remaining folder has the same <c>UniqueModName</c> (the game
    /// still loads that copy).
    /// </summary>
    /// <param name="folder">The folder's name under the mods folder (not a path).</param>
    /// <param name="cancellationToken">Checked before the folder is trashed.</param>
    /// <exception cref="DirectoryNotFoundException">The mods folder or the mod's folder doesn't exist.</exception>
    /// <exception cref="QMM.Core.Trash.Exceptions.TrashFailedException">The folder couldn't be trashed; nothing changed.</exception>
    Task<ModRemovalResult> RemoveAsync(string folder, CancellationToken cancellationToken = default);
}