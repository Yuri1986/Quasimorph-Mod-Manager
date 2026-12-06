using System.Formats.Tar;
using System.IO.Abstractions;
using System.IO.Compression;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Exceptions;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdArchiveExtractor" /> with the BCL's zip and tar readers, writing through
/// <see cref="IFileSystem" />. Every entry must stay inside the destination folder; a symbolic link is created only
/// when its target does too. Unix execute bits in the archive are reported, not applied, so the caller marks those
/// files through the OS.
/// </summary>
public sealed class SteamCmdArchiveExtractor : ISteamCmdArchiveExtractor
{
    private const UnixFileMode AnyExecute =
        UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    private readonly IFileSystem _fileSystem;

    public SteamCmdArchiveExtractor(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ExtractAsync(
        string archivePath,
        string destinationFolder,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(archivePath);
        ArgumentNullException.ThrowIfNull(destinationFolder);

        var root = _fileSystem.Path.GetFullPath(destinationFolder);
        _fileSystem.Directory.CreateDirectory(root);
        try
        {
            if (archivePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                return await ExtractZipAsync(archivePath, root, cancellationToken).ConfigureAwait(false);
            }

            if (archivePath.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)
                || archivePath.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase))
            {
                return await ExtractTarGzAsync(archivePath, root, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (InvalidDataException exception)
        {
            throw new SteamCmdArchiveException($"The SteamCMD archive is damaged: {exception.Message}", exception);
        }

        throw new SteamCmdArchiveException($"{_fileSystem.Path.GetFileName(archivePath)} isn't a .zip or .tar.gz archive.");
    }

    private async Task<IReadOnlyList<string>> ExtractZipAsync(string archivePath, string root, CancellationToken cancellationToken)
    {
        var executables = new List<string>();
        var stream = _fileSystem.File.OpenRead(archivePath);
        await using (stream.ConfigureAwait(false))
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            foreach (var entry in archive.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var target = ResolveInside(root, entry.FullName);
                if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
                {
                    _fileSystem.Directory.CreateDirectory(target);
                    continue;
                }

                var entryStream = entry.Open();
                await using (entryStream.ConfigureAwait(false))
                {
                    await WriteFileAsync(target, entryStream, cancellationToken).ConfigureAwait(false);
                }

                // Zip files made on Unix keep the mode in the high 16 bits of the external attributes.
                if ((((UnixFileMode)(entry.ExternalAttributes >> 16)) & AnyExecute) != 0)
                {
                    executables.Add(target);
                }
            }
        }

        return executables;
    }

    private async Task<IReadOnlyList<string>> ExtractTarGzAsync(string archivePath, string root, CancellationToken cancellationToken)
    {
        var executables = new List<string>();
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
                        var target = ResolveInside(root, entry.Name);
                        switch (entry.EntryType)
                        {
                            case TarEntryType.Directory:
                                _fileSystem.Directory.CreateDirectory(target);
                                break;
                            case TarEntryType.RegularFile or TarEntryType.V7RegularFile or TarEntryType.ContiguousFile:
                                await WriteFileAsync(target, entry.DataStream, cancellationToken).ConfigureAwait(false);
                                if ((entry.Mode & AnyExecute) != 0)
                                {
                                    executables.Add(target);
                                }

                                break;
                            case TarEntryType.SymbolicLink:
                                CreateSymbolicLink(root, target, entry.LinkName);
                                break;
                            case TarEntryType.GlobalExtendedAttributes or TarEntryType.ExtendedAttributes
                                or TarEntryType.LongLink or TarEntryType.LongPath:
                                break;
                            default:
                                throw new SteamCmdArchiveException(
                                    $"The SteamCMD archive has an entry of an unsupported type ({entry.EntryType}): {entry.Name}");
                        }
                    }
                }
            }
        }

        return executables;
    }

    private async Task WriteFileAsync(string target, Stream? content, CancellationToken cancellationToken)
    {
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(target)!);
        var output = _fileSystem.File.Create(target);
        await using (output.ConfigureAwait(false))
        {
            if (content is not null)
            {
                await content.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private void CreateSymbolicLink(string root, string target, string linkName)
    {
        var parent = _fileSystem.Path.GetDirectoryName(target)!;
        if (_fileSystem.Path.IsPathRooted(linkName))
        {
            throw Escapes(linkName);
        }

        _ = ResolveInside(root, _fileSystem.Path.GetRelativePath(root, _fileSystem.Path.Combine(parent, linkName)));
        _fileSystem.Directory.CreateDirectory(parent);
        if (_fileSystem.File.Exists(target))
        {
            _fileSystem.File.Delete(target);
        }

        _fileSystem.File.CreateSymbolicLink(target, linkName);
    }

    private string ResolveInside(string root, string entryName)
    {
        if (string.IsNullOrEmpty(entryName) || _fileSystem.Path.IsPathRooted(entryName))
        {
            throw Escapes(entryName);
        }

        var full = _fileSystem.Path.GetFullPath(_fileSystem.Path.Combine(root, entryName));
        var relative = _fileSystem.Path.GetRelativePath(root, full);
        return relative == ".." || relative.StartsWith(".." + _fileSystem.Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || _fileSystem.Path.IsPathRooted(relative)
            ? throw Escapes(entryName)
            : full;
    }

    private static SteamCmdArchiveException Escapes(string entryName) =>
        new($"The SteamCMD archive has an entry outside its folder: {entryName}");
}