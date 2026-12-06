using System.Formats.Tar;
using System.IO.Abstractions;
using System.IO.Compression;
using System.IO.Hashing;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Exceptions;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdArchiveVerifier" /> with the BCL's zip and tar readers. Every zip entry is decompressed and its
/// CRC-32 compared with the one the zip records (the BCL reader doesn't check it), and every tar entry is read through, so a corrupted or cut-short download fails here (the
/// downloader also checks the length against <c>Content-Length</c>).
/// Valve publishes no checksum for the archive and replaces it with each SteamCMD release, so there is no hash to
/// compare against; the HTTPS download from Valve's server is what vouches for its origin.
/// </summary>
public sealed class SteamCmdArchiveVerifier : ISteamCmdArchiveVerifier
{
    private readonly IFileSystem _fileSystem;

    public SteamCmdArchiveVerifier(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public async Task VerifyAsync(string archivePath, string executableName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(archivePath);
        ArgumentNullException.ThrowIfNull(executableName);

        bool hasExecutable;
        try
        {
            hasExecutable = archivePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
                ? await ReadZipAsync(archivePath, executableName, cancellationToken).ConfigureAwait(false)
                : archivePath.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)
                || archivePath.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase)
                    ? await ReadTarGzAsync(archivePath, executableName, cancellationToken).ConfigureAwait(false)
                    : throw new SteamCmdArchiveException(
                    $"{_fileSystem.Path.GetFileName(archivePath)} isn't a .zip or .tar.gz archive.");
        }
        catch (Exception exception) when (exception is InvalidDataException or EndOfStreamException)
        {
            throw new SteamCmdArchiveException($"The SteamCMD archive is damaged: {exception.Message}", exception);
        }

        if (!hasExecutable)
        {
            throw new SteamCmdArchiveException($"The SteamCMD archive doesn't contain {executableName}.");
        }
    }

    private async Task<bool> ReadZipAsync(string archivePath, string executableName, CancellationToken cancellationToken)
    {
        var found = false;
        var stream = _fileSystem.File.OpenRead(archivePath);
        await using (stream.ConfigureAwait(false))
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            foreach (var entry in archive.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
                {
                    continue;
                }

                found |= IsTopLevel(entry.FullName, executableName);
                var crc = new Crc32();
                var content = entry.Open();
                await using (content.ConfigureAwait(false))
                {
                    await crc.AppendAsync(content, cancellationToken).ConfigureAwait(false);
                }

                if (crc.GetCurrentHashAsUInt32() != entry.Crc32)
                {
                    throw new InvalidDataException($"{entry.FullName} doesn't match its checksum");
                }
            }
        }

        return found;
    }

    private async Task<bool> ReadTarGzAsync(string archivePath, string executableName, CancellationToken cancellationToken)
    {
        var found = false;
        var stream = _fileSystem.File.OpenRead(archivePath);
        await using (stream.ConfigureAwait(false))
        {
            var gzip = new GZipStream(stream, CompressionMode.Decompress);
            await using (gzip.ConfigureAwait(false))
            {
                var reader = new TarReader(gzip);
                await using (reader.ConfigureAwait(false))
                {
                    while (await reader.GetNextEntryAsync(copyData: false, cancellationToken).ConfigureAwait(false) is { } entry)
                    {
                        found |= entry.EntryType is TarEntryType.RegularFile or TarEntryType.V7RegularFile
                                     or TarEntryType.ContiguousFile
                                 && IsTopLevel(entry.Name, executableName);
                        if (entry.DataStream is { } content)
                        {
                            await content.CopyToAsync(Stream.Null, cancellationToken).ConfigureAwait(false);
                        }
                    }
                }
            }
        }

        return found;
    }

    private static bool IsTopLevel(string entryName, string executableName) =>
        string.Equals(
            entryName.StartsWith("./", StringComparison.Ordinal) ? entryName[2..] : entryName,
            executableName,
            StringComparison.Ordinal);
}