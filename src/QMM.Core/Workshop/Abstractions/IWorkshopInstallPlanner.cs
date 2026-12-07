using QMM.Core.Workshop.Models;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Workshop.Abstractions;

/// <summary>
/// Turns Steam's answer for one Workshop item into an install request or the reason it can't be installed; shared by
/// the download queue and mod updates.
/// </summary>
public interface IWorkshopInstallPlanner
{
    /// <summary>
    /// An install request for an item Steam has for Quasimorph (with its details), else the reason: "It isn't a
    /// Quasimorph item." for another game's item, "It is banned on the Workshop (...)." for a banned one, and
    /// <paramref name="missingReason" /> for an item Steam didn't return.
    /// </summary>
    /// <param name="id">The Workshop ID.</param>
    /// <param name="title">The title to report.</param>
    /// <param name="lookup">Steam's answer for the item, or <see langword="null" /> when it sent none.</param>
    /// <param name="missingReason">The caller's sentence for an item Steam doesn't have (the queue and updates word it
    /// differently).</param>
    WorkshopInstallPlan Plan(ulong id, string title, WorkshopItemLookup? lookup, string missingReason);
}