using System.Formats.Tar;
using System.IO.Abstractions;
using System.IO.Compression;
using System.Runtime.CompilerServices;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdArchiveReader" /> with the BCL's zip and tar readers, reading through
/// <see cref="IFileSystem" />.
/// </summary>
public sealed class SteamCmdArchiveReader : ISteamCmdArchiveReader
{
    private readonly IFileSystem _fileSystem;

    public SteamCmdArchiveReader(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SteamCmdArchiveEntry> ReadAsync(
        string archivePath,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(archivePath);
        var entries = archivePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
            ? ReadZipAsync(archivePath, cancellationToken)
            : archivePath.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)
            || archivePath.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase)
                ? ReadTarGzAsync(archivePath, cancellationToken)
                : throw new SteamCmdArchiveException(
                    $"{_fileSystem.Path.GetFileName(archivePath)} isn't a .zip or .tar.gz archive.");
        var enumerator = entries.GetAsyncEnumerator(cancellationToken);
        await using (enumerator.ConfigureAwait(false))
        {
            while (await TranslateDamageAsync(() => enumerator.MoveNextAsync().AsTask()).ConfigureAwait(false))
            {
                yield return enumerator.Current;
            }
        }
    }

    // The one place where the BCL readers' damage exceptions become SteamCmdArchiveException, for moving to the next
    // entry and for reading an entry's content.
    private static async Task<bool> TranslateDamageAsync(Func<Task<bool>> step)
    {
        try
        {
            return await step().ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is InvalidDataException or EndOfStreamException)
        {
            throw Damaged(exception);
        }
    }

    private static async Task TranslateDamageAsync(Func<Task> step)
    {
        try
        {
            await step().ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is InvalidDataException or EndOfStreamException)
        {
            throw Damaged(exception);
        }
    }

    // EndOfStreamException: the archive was cut short, for example by an interrupted download.
    private static SteamCmdArchiveException Damaged(Exception exception) =>
        new($"The SteamCMD archive is damaged: {exception.Message}", exception);

    private async IAsyncEnumerable<SteamCmdArchiveEntry> ReadZipAsync(
        string archivePath,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var stream = _fileSystem.File.OpenRead(archivePath);
        await using (stream.ConfigureAwait(false))
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            foreach (var entry in archive.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var isFolder = entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\');
                yield return new SteamCmdArchiveEntry(
                    entry.FullName,
                    isFolder ? SteamCmdArchiveEntryKind.Directory : SteamCmdArchiveEntryKind.File,
                    isFolder ? nameof(SteamCmdArchiveEntryKind.Directory) : nameof(SteamCmdArchiveEntryKind.File),
                    // Zip files made on Unix keep the mode in the high 16 bits of the external attributes.
                    (UnixFileMode)(entry.ExternalAttributes >> 16),
                    string.Empty,
                    isFolder ? null : entry.Crc32,
                    isFolder ? _ => Task.CompletedTask : read => TranslateDamageAsync(() => ReadZipEntryAsync(entry, read)));
            }
        }
    }

    private static async Task ReadZipEntryAsync(ZipArchiveEntry entry, Func<Stream, Task> read)
    {
        var content = entry.Open();
        await using (content.ConfigureAwait(false))
        {
            await read(content).ConfigureAwait(false);
        }
    }

    private async IAsyncEnumerable<SteamCmdArchiveEntry> ReadTarGzAsync(
        string archivePath,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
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
                        // The data stream belongs to the reader, which skips past it at the next entry: not disposed here.
                        var content = entry.DataStream;
                        yield return new SteamCmdArchiveEntry(
                            entry.Name,
                            KindOf(entry.EntryType),
                            entry.EntryType.ToString(),
                            entry.Mode,
                            entry.LinkName ?? string.Empty,
                            null,
                            read => content is null ? Task.CompletedTask : TranslateDamageAsync(() => read(content)));
                    }
                }
            }
        }
    }

    private static SteamCmdArchiveEntryKind KindOf(TarEntryType type) => type switch
    {
        TarEntryType.RegularFile or TarEntryType.V7RegularFile or TarEntryType.ContiguousFile => SteamCmdArchiveEntryKind.File,
        TarEntryType.Directory => SteamCmdArchiveEntryKind.Directory,
        TarEntryType.SymbolicLink => SteamCmdArchiveEntryKind.SymbolicLink,
        TarEntryType.GlobalExtendedAttributes or TarEntryType.ExtendedAttributes
            or TarEntryType.LongLink or TarEntryType.LongPath => SteamCmdArchiveEntryKind.Metadata,
        _ => SteamCmdArchiveEntryKind.Other,
    };
}