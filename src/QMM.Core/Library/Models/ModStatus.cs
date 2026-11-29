namespace QMM.Core.Library.Models;

/// <summary>
/// A mod's status in the library (spec: "Library view"). F14 sets <see cref="UpToDate" />,
/// <see cref="UnknownBaseline" />, <see cref="NotUpdatable" /> and <see cref="Disabled" />; the update check (F18) and
/// the GitHub source (F17) set the others.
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
    /// The GitHub release or asset the mod came from is gone.
    /// </summary>
    ReleaseMissing,

    /// <summary>
    /// A GitHub mod pinned to its release.
    /// </summary>
    Pinned,

    /// <summary>
    /// An archive or manual mod, which QMM can't update.
    /// </summary>
    NotUpdatable,

    /// <summary>
    /// The mod is in the game's <c>Disabled</c> list.
    /// </summary>
    Disabled,
}