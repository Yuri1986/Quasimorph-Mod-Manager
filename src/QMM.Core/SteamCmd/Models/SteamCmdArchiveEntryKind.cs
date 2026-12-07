namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// What a <see cref="SteamCmdArchiveEntry" /> is.
/// </summary>
public enum SteamCmdArchiveEntryKind
{
    /// <summary>
    /// A regular file (in a zip: every entry that isn't a folder).
    /// </summary>
    File,

    /// <summary>
    /// A folder.
    /// </summary>
    Directory,

    /// <summary>
    /// A symbolic link (tar only); its target is <see cref="SteamCmdArchiveEntry.LinkName" />.
    /// </summary>
    SymbolicLink,

    /// <summary>
    /// A tar header entry that only carries metadata for other entries (extended attributes, long names).
    /// </summary>
    Metadata,

    /// <summary>
    /// Any other tar entry type (hard links, devices, ...); <see cref="SteamCmdArchiveEntry.TypeName" /> names it.
    /// </summary>
    Other,
}