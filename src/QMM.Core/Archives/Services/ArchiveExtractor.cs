using System.Formats.Tar;
using System.IO.Abstractions;
using System.IO.Compression;

using QMM.Core.Archives.Abstractions;
using QMM.Core.Archives.Exceptions;
using QMM.Core.Archives.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Models;

namespace QMM.Core.Archives.Services;

/// <summary>
/// <see cref="IArchiveExtractor" /> on <c>System.IO.Compression</c> and <c>System.Formats.Tar</c>. A zip's names are
/// all checked before anything is written; a tar is streamed, so each entry is checked before it is written. Sizes
/// are counted while writing, so a header that lies about its size can't get past the cap.
/// </summary>
public sealed class ArchiveExtractor : IArchiveExtractor
{
    private const int UnixFileTypeMask = 0xF000;
    private const int UnixSymbolicLink = 0xA000;

    private readonly IFileSystem _fileSystem;
    private readonly IArchiveEntryPathResolver _pathResolver;
    private readonly ILimitedStreamCopier _copier;
    private readonly ArchiveLimits _limits;

    public ArchiveExtractor(
        IFileSystem fileSystem,
        IArchiveEntryPathResolver pathResolver,
        ILimitedStreamCopier copier,
        ArchiveLimits limits)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(pathResolver);
        ArgumentNullException.ThrowIfNull(copier);
        ArgumentNullException.ThrowIfNull(limits);
        _fileSystem = fileSystem;
        _pathResolver = pathResolver;
        _copier = copier;
        _limits = limits;
    }

    /// <inheritdoc />
    public bool IsSupported(string archivePath) => IsZip(archivePath) || IsTarGz(archivePath);

    /// <inheritdoc />
    public async Task ExtractAsync(string archivePath, string destinationFolder, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationFolder);
        var name = _fileSystem.Path.GetFileName(archivePath);
        if (!IsSupported(archivePath))
        {
            throw new ArchiveExtractionException($"{name} isn't a .zip, .tar.gz or .tgz archive.");
        }

        var budget = new ByteBudget(
            _limits.MaxTotalBytes,
            () => new ArchiveExtractionException($"{name} would extract to more than {_limits.MaxTotalSizeText}, so it was rejected."));
        // Set once the destination exists: an error creating it reaches the caller as it is, like before extracting.
        var created = false;
        try
        {
            // Creating the folder can wait on a slow drive, and opening a zip reads its whole central directory
            // synchronously, so both run on the thread pool, off the caller's (UI) thread.
            await Task.Run(
                async () =>
                {
                    _fileSystem.Directory.CreateDirectory(destinationFolder);
                    created = true;
                    if (IsZip(archivePath))
                    {
                        await ExtractZipAsync(archivePath, destinationFolder, name, budget, cancellationToken).ConfigureAwait(false);
                    }
                    else
                    {
                        await ExtractTarGzAsync(archivePath, destinationFolder, name, budget, cancellationToken).ConfigureAwait(false);
                    }
                },
                cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidDataException exception) when (created)
        {
            throw new ArchiveExtractionException($"{name} is damaged or isn't a valid archive: {exception.Message}", exception);
        }
        catch (Exception exception) when (created && exception is IOException or UnauthorizedAccessException)
        {
            throw new ArchiveExtractionException($"{name} couldn't be extracted: {exception.Message}", exception);
        }
    }

    private static bool IsZip(string path) => path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);

    private static bool IsTarGz(string path) =>
        path.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase);

    private async Task ExtractZipAsync(
        string archivePath, string destination, string name, ByteBudget budget, CancellationToken cancellationToken)
    {
        var stream = _fileSystem.File.OpenRead(archivePath);
        await using var streamScope = stream.ConfigureAwait(false);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        if (zip.Entries.Count > _limits.MaxEntries)
        {
            throw TooManyEntries(name);
        }

        var root = _pathResolver.Resolve(destination, ".");
        var planned = new List<(ZipArchiveEntry Entry, string Path)>(zip.Entries.Count);
        foreach (var entry in zip.Entries)
        {
            var path = _pathResolver.Resolve(destination, entry.FullName);
            if (((entry.ExternalAttributes >> 16) & UnixFileTypeMask) == UnixSymbolicLink)
            {
                throw Link(entry.FullName);
            }

            planned.Add((entry, path));
        }

        foreach (var (entry, path) in planned)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
            {
                _fileSystem.Directory.CreateDirectory(path);
                continue;
            }

            var input = entry.Open();
            await using var inputScope = input.ConfigureAwait(false);
            await WriteFileAsync(input, path, root, entry.FullName, budget, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task ExtractTarGzAsync(
        string archivePath, string destination, string name, ByteBudget budget, CancellationToken cancellationToken)
    {
        var stream = _fileSystem.File.OpenRead(archivePath);
        await using var streamScope = stream.ConfigureAwait(false);
        var gzip = new GZipStream(stream, CompressionMode.Decompress);
        await using var gzipScope = gzip.ConfigureAwait(false);
        var reader = new TarReader(gzip);
        await using var readerScope = reader.ConfigureAwait(false);
        var root = _pathResolver.Resolve(destination, ".");
        var count = 0;
        while (await reader.GetNextEntryAsync(copyData: false, cancellationToken).ConfigureAwait(false) is { } entry)
        {
            if (++count > _limits.MaxEntries)
            {
                throw TooManyEntries(name);
            }

            switch (entry.EntryType)
            {
                case TarEntryType.Directory:
                    _fileSystem.Directory.CreateDirectory(_pathResolver.Resolve(destination, entry.Name));
                    break;
                case TarEntryType.RegularFile or TarEntryType.V7RegularFile or TarEntryType.ContiguousFile:
                    var path = _pathResolver.Resolve(destination, entry.Name);
                    await WriteFileAsync(entry.DataStream ?? Stream.Null, path, root, entry.Name, budget, cancellationToken).ConfigureAwait(false);
                    break;
                case TarEntryType.SymbolicLink or TarEntryType.HardLink:
                    throw Link(entry.Name);
                case TarEntryType.GlobalExtendedAttributes:
                    break;
                default:
                    throw new ArchiveExtractionException(
                        $"The archive was rejected: its entry \"{entry.Name}\" is a {entry.EntryType} entry, not a file or folder.");
            }
        }
    }

    private async Task WriteFileAsync(
        Stream input, string path, string root, string entryName, ByteBudget budget, CancellationToken cancellationToken)
    {
        if (string.Equals(path, root, StringComparison.Ordinal))
        {
            throw new ArchiveExtractionException($"The archive was rejected: its entry \"{entryName}\" has no file name.");
        }

        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(path)!);
        await _copier.CopyToFileAsync(input, path, budget, onProgress: null, cancellationToken).ConfigureAwait(false);
    }

    private ArchiveExtractionException TooManyEntries(string name) =>
        new($"{name} has more than {_limits.MaxEntriesText} entries, so it was rejected.");

    private static ArchiveExtractionException Link(string entryName) =>
        new($"The archive was rejected: its entry \"{entryName}\" is a link, and QMM doesn't extract links.");
}