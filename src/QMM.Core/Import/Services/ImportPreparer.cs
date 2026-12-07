using System.IO.Abstractions;
using System.Security.Cryptography;

using Microsoft.Extensions.Logging;

using QMM.Core.Archives.Abstractions;
using QMM.Core.Archives.Exceptions;
using QMM.Core.Archives.Models;
using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Exceptions;
using QMM.Core.Import.Models;
using QMM.Core.Library.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Models;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.Import.Services;

/// <summary>
/// <see cref="IImportPreparer" />: a staging folder from <see cref="IStagingArea" />, extraction by
/// <see cref="IArchiveExtractor" /> or a capped copy, then <see cref="IModRootFinder" />. Every failure deletes the
/// staging folder before it is reported. The file work (checks, the staging folder, hashing, copying) runs on the
/// thread pool, off the caller's (UI) thread.
/// </summary>
public sealed class ImportPreparer : IImportPreparer
{
    private static readonly string[] UnpackFirstExtensions = [".7z", ".rar"];

    private readonly IFileSystem _fileSystem;
    private readonly IArchiveExtractor _extractor;
    private readonly IStagingArea _staging;
    private readonly IModRootFinder _rootFinder;
    private readonly IClock _clock;
    private readonly ILimitedStreamCopier _copier;
    private readonly ArchiveLimits _limits;
    private readonly ILogger<ImportPreparer> _logger;

    public ImportPreparer(
        IFileSystem fileSystem,
        IArchiveExtractor extractor,
        IStagingArea staging,
        IModRootFinder rootFinder,
        IClock clock,
        ILimitedStreamCopier copier,
        ArchiveLimits limits,
        ILogger<ImportPreparer> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(extractor);
        ArgumentNullException.ThrowIfNull(staging);
        ArgumentNullException.ThrowIfNull(rootFinder);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(copier);
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _extractor = extractor;
        _staging = staging;
        _rootFinder = rootFinder;
        _clock = clock;
        _copier = copier;
        _limits = limits;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ImportPackage> PrepareArchiveAsync(string archivePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivePath);
        return await Task.Run(() => PrepareArchiveOnPoolAsync(archivePath, cancellationToken), cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ImportPackage> PrepareFolderAsync(string folderPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folderPath);
        return await Task.Run(() => PrepareFolderOnPoolAsync(folderPath, cancellationToken), cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<ImportPackage> PrepareArchiveOnPoolAsync(string archivePath, CancellationToken cancellationToken)
    {
        var name = _fileSystem.Path.GetFileName(archivePath);
        EnsureImportable(archivePath, name);
        return await PrepareAsync(name, async staging =>
        {
            string sha256;
            var stream = _fileSystem.File.OpenRead(archivePath);
            await using (stream.ConfigureAwait(false))
            {
                sha256 = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false));
            }

            await _extractor.ExtractAsync(archivePath, staging, cancellationToken).ConfigureAwait(false);
            return new ArchiveModSource(name, sha256, _clock.UtcNow);
        }, cancellationToken).ConfigureAwait(false);
    }

    private void EnsureImportable(string archivePath, string name)
    {
        if (UnpackFirstExtensions.FirstOrDefault(extension => archivePath.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) is { } unpackFirst)
        {
            throw new ModImportException(
                $"{name} is a {unpackFirst} archive, which QMM can't open. Unpack it and use 'Add folder' instead.");
        }

        if (!_extractor.IsSupported(archivePath))
        {
            throw new ModImportException($"{name} isn't a .zip, .tar.gz or .tgz archive.");
        }

        if (!_fileSystem.File.Exists(archivePath))
        {
            throw new ModImportException($"{archivePath} doesn't exist.");
        }
    }

    private async Task<ImportPackage> PrepareFolderOnPoolAsync(string folderPath, CancellationToken cancellationToken)
    {
        var source = _fileSystem.Path.TrimEndingDirectorySeparator(_fileSystem.Path.GetFullPath(folderPath));
        if (!_fileSystem.Directory.Exists(source))
        {
            throw new ModImportException($"{folderPath} doesn't exist.");
        }

        var leaf = _fileSystem.Path.GetFileName(source);
        var name = string.IsNullOrEmpty(leaf) ? source : leaf;
        return await PrepareAsync(name, async staging =>
        {
            if (staging.StartsWith(source + _fileSystem.Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                throw new ModImportException($"{source} holds QMM's own staging folder, so it can't be imported.");
            }

            var target = _fileSystem.Path.Combine(staging, string.IsNullOrEmpty(leaf) ? "folder" : leaf);
            await CopyFolderAsync(source, target, new CopyBudget(_limits, name), cancellationToken).ConfigureAwait(false);
            return new ArchiveModSource(name, null, _clock.UtcNow);
        }, cancellationToken).ConfigureAwait(false);
    }

    private async Task<ImportPackage> PrepareAsync(
        string name,
        Func<string, Task<ArchiveModSource>> fill,
        CancellationToken cancellationToken)
    {
        var staging = _staging.CreateFolder();
        try
        {
            var source = await fill(staging).ConfigureAwait(false);
            var roots = await _rootFinder.FindAsync(staging, cancellationToken).ConfigureAwait(false);
            if (roots.Count == 0)
            {
                throw new ModImportException($"No modmanifest.json found in {name}.", ModImportFailure.NoManifest);
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Prepared {ImportName} for import: {ModCount} mods found", name, roots.Count);
            }

            return new ImportPackage(name, staging, roots, source);
        }
        catch (ArchiveExtractionException exception)
        {
            await _staging.DeleteFolderAsync(staging).ConfigureAwait(false);
            throw new ModImportException(exception.Message, exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await _staging.DeleteFolderAsync(staging).ConfigureAwait(false);
            throw new ModImportException($"{name} couldn't be imported: {exception.Message}", exception);
        }
        catch
        {
            await _staging.DeleteFolderAsync(staging).ConfigureAwait(false);
            throw;
        }
    }

    private async Task CopyFolderAsync(string source, string target, CopyBudget budget, CancellationToken cancellationToken)
    {
        _fileSystem.Directory.CreateDirectory(target);
        foreach (var entry in _fileSystem.DirectoryInfo.New(source).EnumerateFileSystemInfos().OrderBy(info => info.Name, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (entry.LinkTarget is not null)
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Skipped the link {LinkPath} while copying a folder for import", entry.FullName);
                }

                continue;
            }

            budget.CountEntry();
            var destination = _fileSystem.Path.Combine(target, entry.Name);
            if (entry is IDirectoryInfo)
            {
                await CopyFolderAsync(entry.FullName, destination, budget, cancellationToken).ConfigureAwait(false);
                continue;
            }

            var input = _fileSystem.File.OpenRead(entry.FullName);
            await using var inputScope = input.ConfigureAwait(false);
            await _copier.CopyToFileAsync(input, destination, budget.Bytes, onProgress: null, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// What one folder copy may still write: entries counted here, bytes in the shared <see cref="ByteBudget" />.
    /// </summary>
    private sealed class CopyBudget
    {
        private int _entries;

        private readonly ArchiveLimits _limits;
        private readonly string _folderName;

        public CopyBudget(ArchiveLimits limits, string folderName)
        {
            ArgumentNullException.ThrowIfNull(limits);
            ArgumentNullException.ThrowIfNull(folderName);
            _limits = limits;
            _folderName = folderName;
            Bytes = new ByteBudget(
                limits.MaxTotalBytes,
                () => new ModImportException($"{folderName} is larger than {limits.MaxTotalSizeText}, so it wasn't imported."));
        }

        public ByteBudget Bytes { get; }

        public void CountEntry()
        {
            if (++_entries > _limits.MaxEntries)
            {
                throw new ModImportException(
                    $"{_folderName} holds more than {_limits.MaxEntriesText} files and folders, so it wasn't imported.");
            }
        }
    }
}