namespace QMM.Core.Trash.Models;

/// <summary>
/// Where a trashed item went.
/// </summary>
public enum TrashDestination
{
    /// <summary>
    /// The OS's own trash, from where the user can restore it with the file manager.
    /// </summary>
    SystemTrash,

    /// <summary>
    /// <c>&lt;AppData&gt;/trash/&lt;timestamp&gt;</c>, because the system trash failed.
    /// </summary>
    FallbackFolder,
}