using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.Abstractions;

/// <summary>
/// Keeps the stored current list in step with each save of the load order (spec "Mod lists"): after Apply to game the
/// current list holds what was written, with its missing mods kept at their places. A list just loaded or just saved as
/// a new list already holds what is written, so its own save doesn't write it again. Register it as a singleton: it
/// follows the library's saves for the whole run.
/// </summary>
public interface ICurrentListSync
{
    /// <summary>
    /// Writes the staged load order of <paramref name="list" />, which was just loaded (or created) and made current;
    /// the stored list stays as it is, with the mods that aren't installed.
    /// </summary>
    Task ApplyLoadedListAsync(ModList list);

    /// <summary>
    /// Writes the staged load order after <paramref name="list" /> was just stored as the new current list with the same
    /// content, so it isn't written twice.
    /// </summary>
    Task SaveForNewListAsync(ModList list);
}