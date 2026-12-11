namespace QMM.Core.Library.Models;

/// <summary>
/// What the Inactive list is sorted by (issue #177).
/// </summary>
public enum ModSortKey
{
    /// <summary>
    /// The title shown in the list.
    /// </summary>
    Name,

    /// <summary>
    /// The author's name (Steam persona, GitHub owner, or the manifest's author).
    /// </summary>
    Author,

    /// <summary>
    /// When QMM installed or adopted the mod; unknown for mods QMM doesn't track.
    /// </summary>
    Installed,

    /// <summary>
    /// When the installed copy was published: the Workshop item's upload time, or the GitHub release's publish time;
    /// unknown for other mods.
    /// </summary>
    Updated,
}