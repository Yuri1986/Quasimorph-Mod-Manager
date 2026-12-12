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
using QMM.Core.ModBackups.Abstractions;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Models;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.Import.Services;

/// <summary>
/// <see cref="IImportPreparer" />: a staging folder from <see cref="IStagingArea" />, extraction by
/// <see cref="IArchiveExtractor" /> or a capped copy, then <see cref="IModRootFinder" /> and, for a QMM backup,
/// <see cref="IModBackupReader" />. Every failure deletes the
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
    private readonly IFolderCopier _folderCopier;
    private readonly IPathContainment _containment;
    private readonly ArchiveLimits _limits;
    private readonly IModBackupReader _backups;
    private readonly ILogger<ImportPreparer> _logger;

    public ImportPreparer(
        IFileSystem fileSystem,
        IArchiveExtractor extractor,
        IStagingArea staging,
        IModRootFinder rootFinder,
        IClock clock,
        IFolderCopier folderCopier,
        IPathContainment containment,
        ArchiveLimits limits,
        IModBackupReader backups,
        ILogger<ImportPreparer> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(extractor);
        ArgumentNullException.ThrowIfNull(staging);
        ArgumentNullException.ThrowIfNull(rootFinder);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(folderCopier);
        ArgumentNullException.ThrowIfNull(containment);
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(backups);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _extractor = extractor;
        _staging = staging;
        _rootFinder = rootFinder;
        _clock = clock;
        _folderCopier = folderCopier;
        _containment = containment;
        _limits = limits;
        _backups = backups;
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

    /// <inheritdoc />
    public async Task<ImportPackage> PrepareAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return await Task.Run(
                () => _fileSystem.Directory.Exists(path)
                    ? PrepareFolderOnPoolAsync(path, cancellationToken)
                    : PrepareArchiveOnPoolAsync(path, cancellationToken),
                cancellationToken)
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
            throw new ModImportException($"{name} isn't a {ArchiveFormats.ExtensionsText} archive.");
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
            if (_containment.IsInside(source, staging))
            {
                throw new ModImportException($"{source} holds QMM's own staging folder, so it can't be imported.");
            }

            var target = _fileSystem.Path.Combine(staging, string.IsNullOrEmpty(leaf) ? "folder" : leaf);
            await _folderCopier.CopyAsync(source, target, new FolderCopyOptions(SkipLinks: true, CreateBudget(name)), cancellationToken)
                .ConfigureAwait(false);
            return new ArchiveModSource(name, null, _clock.UtcNow);
        }, cancellationToken).ConfigureAwait(false);
    }

    private FolderCopyBudget CreateBudget(string folderName) => new(
        _limits.MaxEntries,
        () => new ModImportException(
            $"{folderName} holds more than {_limits.MaxEntriesText} files and folders, so it wasn't imported."),
        new ByteBudget(
            _limits.MaxTotalBytes,
            () => new ModImportException($"{folderName} is larger than {_limits.MaxTotalSizeText}, so it wasn't imported.")));

    private async Task<ImportPackage> PrepareAsync(
        string name,
        Func<string, Task<ArchiveModSource>> fill,
        CancellationToken cancellationToken)
    {
        string? staging = null;
        var prepared = false;
        try
        {
            staging = _staging.CreateFolder();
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

            var restored = await _backups.ReadAsync(staging, roots, cancellationToken).ConfigureAwait(false);
            prepared = true;
            return new ImportPackage(name, staging, roots, source, restored);
        }
        catch (ArchiveExtractionException exception)
        {
            throw new ModImportException(exception.Message, exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ModImportException($"{name} couldn't be imported: {exception.Message}", exception);
        }
        finally
        {
            // The package owns the staging folder once it is returned; on any failure it goes here.
            if (!prepared && staging is not null)
            {
                await _staging.DeleteFolderAsync(staging).ConfigureAwait(false);
            }
        }
    }
}