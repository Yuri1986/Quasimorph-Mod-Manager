namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// One entry of a SteamCMD archive, valid only until the reader moves to the next entry.
/// </summary>
public sealed class SteamCmdArchiveEntry
{
    private readonly Func<Func<Stream, Task>, Task> _readContent;

    /// <param name="name">The entry's path inside the archive, as stored.</param>
    /// <param name="kind">What the entry is.</param>
    /// <param name="typeName">The archive format's own name for the entry type (the tar entry type), for messages.</param>
    /// <param name="mode">The Unix permissions stored with the entry, or none.</param>
    /// <param name="linkName">A symbolic link's target; empty otherwise.</param>
    /// <param name="crc32">The checksum a zip records for a file entry; <see langword="null" /> otherwise.</param>
    /// <param name="readContent">Runs a callback on the entry's content, if it has any, and disposes what it opened.</param>
    public SteamCmdArchiveEntry(
        string name,
        SteamCmdArchiveEntryKind kind,
        string typeName,
        UnixFileMode mode,
        string linkName,
        uint? crc32,
        Func<Func<Stream, Task>, Task> readContent)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(typeName);
        ArgumentNullException.ThrowIfNull(linkName);
        ArgumentNullException.ThrowIfNull(readContent);
        Name = name;
        Kind = kind;
        TypeName = typeName;
        Mode = mode;
        LinkName = linkName;
        Crc32 = crc32;
        _readContent = readContent;
    }

    /// <summary>
    /// The entry's path inside the archive, as stored.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// What the entry is.
    /// </summary>
    public SteamCmdArchiveEntryKind Kind { get; }

    /// <summary>
    /// The archive format's own name for the entry type, for messages.
    /// </summary>
    public string TypeName { get; }

    /// <summary>
    /// The Unix permissions stored with the entry (a zip made on Unix keeps them in its external attributes).
    /// </summary>
    public UnixFileMode Mode { get; }

    /// <summary>
    /// A symbolic link's target; empty for other entries.
    /// </summary>
    public string LinkName { get; }

    /// <summary>
    /// The CRC-32 a zip records for a file entry (the BCL reader doesn't check it); <see langword="null" /> for tar
    /// entries and zip folders.
    /// </summary>
    public uint? Crc32 { get; }

    /// <summary>
    /// Runs <paramref name="read" /> on the entry's content. Does nothing when the entry has no content (a zip folder,
    /// a tar entry without data). The stream is only valid during the call.
    /// </summary>
    public Task ReadContentAsync(Func<Stream, Task> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        return _readContent(read);
    }
}