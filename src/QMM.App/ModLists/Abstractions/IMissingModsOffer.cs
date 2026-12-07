using QMM.Core.Library.Models;
using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.Abstractions;

/// <summary>
/// After a mod list is loaded (spec "Mod lists"): lists its mods that aren't installed and offers to queue the ones QMM
/// can download.
/// </summary>
public interface IMissingModsOffer
{
    /// <summary>
    /// Shows the mods of <paramref name="list" /> missing from <paramref name="installed" />, if any, and queues the
    /// downloadable ones when the user agrees.
    /// </summary>
    Task OfferAsync(ModList list, IReadOnlyList<InstalledMod> installed);
}