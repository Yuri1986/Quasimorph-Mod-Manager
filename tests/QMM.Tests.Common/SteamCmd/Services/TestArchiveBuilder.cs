using System.Formats.Tar;
using System.IO.Compression;
using System.Text;

namespace QMM.Tests.Common.SteamCmd.Services;

/// <summary>
/// Builds small <c>.tar.gz</c> and <c>.zip</c> archives in memory, with Unix modes, for SteamCMD bootstrap tests.
/// </summary>
public sealed class TestArchiveBuilder
{
    private const UnixFileMode Regular =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;

    private const UnixFileMode Executable =
        Regular | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    private readonly List<(string Name, string? Content, bool Executable, string? LinkTarget)> _entries = [];

    /// <summary>
    /// Adds a regular file (or, with a trailing <c>/</c> and no content, a folder).
    /// </summary>
    public TestArchiveBuilder File(string name, string? content = "", bool executable = false)
    {
        _entries.Add((name, content, executable, null));
        return this;
    }

    /// <summary>
    /// Adds a symbolic link (tar only).
    /// </summary>
    public TestArchiveBuilder SymbolicLink(string name, string target)
    {
        _entries.Add((name, null, false, target));
        return this;
    }

    /// <summary>
    /// The archive as <c>.tar.gz</c> bytes.
    /// </summary>
    public byte[] ToTarGz()
    {
        using var buffer = new MemoryStream();
        using (var gzip = new GZipStream(buffer, CompressionLevel.Fastest, leaveOpen: true))
        using (var writer = new TarWriter(gzip, TarEntryFormat.Pax, leaveOpen: true))
        {
            foreach (var (name, content, executable, linkTarget) in _entries)
            {
                if (linkTarget is not null)
                {
                    writer.WriteEntry(new PaxTarEntry(TarEntryType.SymbolicLink, name) { LinkName = linkTarget });
                }
                else if (name.EndsWith('/'))
                {
                    writer.WriteEntry(new PaxTarEntry(TarEntryType.Directory, name) { Mode = Executable });
                }
                else
                {
                    writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name)
                    {
                        Mode = executable ? Executable : Regular,
                        DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content ?? string.Empty)),
                    });
                }
            }
        }

        return buffer.ToArray();
    }

    /// <summary>
    /// The archive as <c>.zip</c> bytes, with Unix modes in the external attributes.
    /// </summary>
    public byte[] ToZip()
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content, executable, _) in _entries)
            {
                var entry = archive.CreateEntry(name);
                entry.ExternalAttributes = (int)(executable ? Executable : Regular) << 16;
                if (!name.EndsWith('/'))
                {
                    using var stream = entry.Open();
                    stream.Write(Encoding.UTF8.GetBytes(content ?? string.Empty));
                }
            }
        }

        return buffer.ToArray();
    }
}