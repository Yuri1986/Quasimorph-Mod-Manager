using QMM.Core.Installation.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Workshop.Abstractions;

/// <summary>
/// Creates the <see cref="IModSource" /> that installs one Workshop item downloaded by SteamCMD.
/// </summary>
public interface IWorkshopModSourceFactory
{
    /// <summary>
    /// The source for item <paramref name="id" /> in <paramref name="downloadFolder" /> (the path SteamCMD reported).
    /// </summary>
    /// <param name="id">The Workshop ID.</param>
    /// <param name="downloadFolder">SteamCMD's folder for the item.</param>
    /// <param name="details">The item's details from the same API answer used for the update check, or
    /// <see langword="null" /> when the call failed: the folder is then named <c>"&lt;id&gt;"</c> and the baseline is
    /// unknown.</param>
    IModSource Create(ulong id, string downloadFolder, WorkshopItemDetails? details);
}