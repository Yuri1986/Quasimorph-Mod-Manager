using System.Formats.Tar;
using System.IO.Compression;
using System.Text;

namespace QMM.Tests.Common.Import.Services;

/// <summary>
/// Builds <c>.zip</c> and <c>.tar.gz</c> archives in memory from a list of entries, including unsafe ones (names
/// with <c>..</c>, absolute names, links) that normal tools refuse to create, and executable files with their Unix
/// mode (for the SteamCMD bootstrap).
/// </summary>
public sealed class TestArchive
{
    private const int UnixSymbolicLinkAttributes = 0xA1FF << 16;

    private const UnixFileMode ExecutableMode =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
        | UnixFileMode.GroupRead | UnixFileMode.GroupExecute
        | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    private readonly List<(string Name, string? Content, string? LinkTarget, UnixFileMode? Mode)> _entries = [];

    /// <summary>
    /// Adds a file entry.
    /// </summary>
    public TestArchive File(string name, string content)
    {
        _entries.Add((name, content, null, null));
        return this;
    }

    /// <summary>
    /// Adds a file entry with the Unix mode <c>rwxr-xr-x</c> (in a zip, in the high 16 bits of the external
    /// attributes, as zip tools on Unix store it).
    /// </summary>
    public TestArchive ExecutableFile(string name, string content)
    {
        _entries.Add((name, content, null, ExecutableMode));
        return this;
    }

    /// <summary>
    /// Adds a folder entry; <paramref name="name" /> should end with <c>/</c> for a zip.
    /// </summary>
    public TestArchive Folder(string name)
    {
        _entries.Add((name, null, null, null));
        return this;
    }

    /// <summary>
    /// Adds a symbolic link entry.
    /// </summary>
    public TestArchive Link(string name, string target)
    {
        _entries.Add((name, null, target, null));
        return this;
    }

    /// <summary>
    /// Adds a <c>modmanifest.json</c> with <paramref name="uniqueModName" /> under <paramref name="folder" /> (empty for
    /// the archive's top level), plus a DLL next to it.
    /// </summary>
    public TestArchive Mod(string folder, string uniqueModName)
    {
        var prefix = string.IsNullOrEmpty(folder) ? string.Empty : folder.TrimEnd('/') + "/";
        return File(prefix + "modmanifest.json", $$"""{ "UniqueModName": "{{uniqueModName}}" }""")
            .File(prefix + uniqueModName + ".dll", "dll");
    }

    /// <summary>
    /// The archive as a zip.
    /// </summary>
    public byte[] ToZip()
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content, linkTarget, mode) in _entries)
            {
                var entry = zip.CreateEntry(name);
                if (linkTarget is not null)
                {
                    entry.ExternalAttributes = UnixSymbolicLinkAttributes;
                }
                else if (mode is { } unixMode)
                {
                    entry.ExternalAttributes = (int)unixMode << 16;
                }

                if (content is not null || linkTarget is not null)
                {
                    using var entryStream = entry.Open();
                    entryStream.Write(Encoding.UTF8.GetBytes(content ?? linkTarget!));
                }
            }
        }

        return stream.ToArray();
    }

    /// <summary>
    /// The archive as a gzip-compressed tar.
    /// </summary>
    public byte[] ToTarGz()
    {
        using var stream = new MemoryStream();
        using (var gzip = new GZipStream(stream, CompressionLevel.Fastest, leaveOpen: true))
        using (var tar = new TarWriter(gzip, TarEntryFormat.Pax, leaveOpen: true))
        {
            foreach (var (name, content, linkTarget, mode) in _entries)
            {
                if (linkTarget is not null)
                {
                    tar.WriteEntry(new PaxTarEntry(TarEntryType.SymbolicLink, name) { LinkName = linkTarget });
                }
                else if (content is null)
                {
                    tar.WriteEntry(new PaxTarEntry(TarEntryType.Directory, name));
                }
                else
                {
                    var entry = new PaxTarEntry(TarEntryType.RegularFile, name)
                    {
                        DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content)),
                    };
                    if (mode is { } unixMode)
                    {
                        entry.Mode = unixMode;
                    }

                    tar.WriteEntry(entry);
                }
            }
        }

        return stream.ToArray();
    }
}