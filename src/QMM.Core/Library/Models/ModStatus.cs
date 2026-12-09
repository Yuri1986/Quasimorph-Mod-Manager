namespace QMM.Core.Library.Models;

/// <summary>
/// A mod's status in the library (spec: "Library view"). The update-related values come from the last update check
/// (F18).
/// </summary>
public enum ModStatus
{
    /// <summary>
    /// A Workshop or GitHub mod with a known baseline and no known update.
    /// </summary>
    UpToDate,

    /// <summary>
    /// A newer version exists.
    /// </summary>
    UpdateAvailable,

    /// <summary>
    /// A Workshop mod QMM didn't install, so its installed version is unknown.
    /// </summary>
    UnknownBaseline,

    /// <summary>
    /// The Workshop item no longer exists.
    /// </summary>
    RemovedFromWorkshop,

    /// <summary>
    /// Steam banned the Workshop item; the library warns about it (a ban can mean malware).
    /// </summary>
    BannedOnWorkshop,

    /// <summary>
    /// The GitHub release or asset the mod came from is gone.
    /// </summary>
    ReleaseMissing,

    /// <summary>
    /// A GitHub mod pinned to its release, or a pinned Workshop mod with no known newer version.
    /// </summary>
    Pinned,

    /// <summary>
    /// A pinned Workshop mod whose item has a newer version; the library shows it greyed and offers no update until the
    /// mod is unpinned.
    /// </summary>
    PinnedUpdateAvailable,

    /// <summary>
    /// An archive or manual mod, which QMM can't update.
    /// </summary>
    NotUpdatable,

    /// <summary>
    /// The mod is in the game's <c>Disabled</c> list.
    /// </summary>
    Disabled,
}