using QMM.Core.Library.Models;

namespace QMM.Core.Library.Abstractions;

/// <summary>
/// Works out the status the library shows for a mod from what is installed and what the last update check found.
/// </summary>
public interface IModStatusResolver
{
    /// <summary>
    /// Returns <see cref="ModStatus.Disabled" /> for a mod in <paramref name="loadOrder" />'s <c>Disabled</c> list;
    /// otherwise <see cref="ModStatus.NotUpdatable" /> for archive and manual mods, <see cref="ModStatus.Pinned" /> for
    /// a pinned GitHub mod, <see cref="ModStatus.BannedOnWorkshop" /> for a Workshop mod the last check found banned
    /// (also with an unknown baseline or pinned: a ban can mean malware), <see cref="ModStatus.PinnedUpdateAvailable" />
    /// for a pinned Workshop mod the last check found a newer version of and <see cref="ModStatus.Pinned" /> for any
    /// other pinned Workshop mod, <see cref="ModStatus.UnknownBaseline" /> for a Workshop mod without a recorded
    /// <c>timeUpdated</c>, and for the rest what the last update check found: <see cref="ModStatus.UpdateAvailable" />,
    /// <see cref="ModStatus.RemovedFromWorkshop" />, <see cref="ModStatus.ReleaseMissing" />, or
    /// <see cref="ModStatus.UpToDate" /> (also before any check). Without a load order no mod counts as disabled.
    /// </summary>
    ModStatus Resolve(InstalledMod mod, ModLoadOrder? loadOrder);
}