namespace QMM.Core.Installation.Models;

/// <summary>
/// The answer to a <see cref="DuplicateConflict" />.
/// </summary>
public enum DuplicateResolution
{
    /// <summary>
    /// Install, then send the other folders to the trash; the mod's source becomes the new one.
    /// </summary>
    Replace,

    /// <summary>
    /// Install anyway and leave the conflict in the Problems panel.
    /// </summary>
    KeepBoth,

    /// <summary>
    /// Don't install; nothing changes.
    /// </summary>
    Cancel,
}