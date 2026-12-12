using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Workshop.Abstractions;

/// <summary>
/// Creates the <see cref="IModSource" /> that installs one Workshop item: downloaded by SteamCMD, or restored from a
/// backup.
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

    /// <summary>
    /// The source for a Workshop mod restored from a backup (spec "Mod backups"): the recorded item and pin, title and
    /// baseline, and nothing to clean up. A new install is named <paramref name="recordedFolder" />, sanitized, or
    /// <c>"&lt;id&gt;"</c> when nothing of it is left.
    /// </summary>
    /// <param name="source">The recorded Workshop item, pin included.</param>
    /// <param name="stagedFolder">The mod's folder in staging.</param>
    /// <param name="title">The recorded title; empty when unknown.</param>
    /// <param name="baseline">The recorded <c>time_updated</c>, or <see langword="null" />.</param>
    /// <param name="recordedFolder">The folder the mod had when it was backed up.</param>
    IModSource Restore(WorkshopModSource source, string stagedFolder, string title, DateTimeOffset? baseline, string recordedFolder);
}