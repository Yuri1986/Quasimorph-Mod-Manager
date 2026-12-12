using QMM.App.ModLists.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.Abstractions;

/// <summary>
/// After a mod list is loaded (spec "Mod lists"): lists its mods that aren't installed and offers to queue the ones QMM
/// can download, or to remove them from the list.
/// </summary>
public interface IMissingModsOffer
{
    /// <summary>
    /// Shows the mods of <paramref name="list" /> missing from <paramref name="installed" />, if any, and queues the
    /// downloadable ones when the user agrees. Changes no list: on <see cref="MissingModsChoice.RemoveFromList" /> the
    /// caller removes the entries the answer names.
    /// </summary>
    Task<MissingModsAnswer> OfferAsync(ModList list, IReadOnlyList<InstalledMod> installed);
}