namespace QMM.Core.SelfUpdate.Models;

/// <summary>
/// What a QMM update check found.
/// </summary>
public enum SelfUpdateCheckStatus
{
    /// <summary>
    /// A newer release is offered.
    /// </summary>
    UpdateAvailable,

    /// <summary>
    /// The update channel has releases, and none is newer than the running copy.
    /// </summary>
    UpToDate,

    /// <summary>
    /// No release is published on the update channel yet, so there was nothing to compare with.
    /// </summary>
    NoReleaseOnChannel,

    /// <summary>
    /// The check failed.
    /// </summary>
    Failed,
}