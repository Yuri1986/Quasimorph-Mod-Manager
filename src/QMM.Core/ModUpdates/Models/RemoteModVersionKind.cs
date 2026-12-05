namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// What the update check found for a mod's source.
/// </summary>
public enum RemoteModVersionKind
{
    /// <summary>
    /// The Workshop item or the GitHub release exists; compare its date (and tag) with the installed one.
    /// </summary>
    Available,

    /// <summary>
    /// Steam no longer has the Workshop item (or it now belongs to another game).
    /// </summary>
    RemovedFromWorkshop,

    /// <summary>
    /// The repository has no usable release any more (GitHub answered 404).
    /// </summary>
    ReleaseMissing,

    /// <summary>
    /// Steam banned the Workshop item (a ban can mean malware); see <see cref="RemoteModVersion.BanReason" />.
    /// </summary>
    Banned,
}