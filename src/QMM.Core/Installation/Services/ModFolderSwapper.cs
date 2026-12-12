using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;

namespace QMM.Core.Installation.Services;

/// <summary>
/// <see cref="IModFolderSwapper" /> on <see cref="IFileSystem" />. The copy is made next to the target, inside the
/// mods folder, so both renames stay on one volume.
/// </summary>
public sealed class ModFolderSwapper : IModFolderSwapper
{
    // Rule 3 keeps only config-like files: an old assembly or data file the new version dropped must not come back.
    private static readonly HashSet<string> UserFileExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".ini", ".cfg", ".config", ".json", ".yaml", ".yml", ".toml",
    };

    private readonly IFileSystem _fileSystem;
    private readonly IFolderCopier _folderCopier;
    private readonly ITrash _trash;
    private readonly ILogger<ModFolderSwapper> _logger;

    public ModFolderSwapper(IFileSystem fileSystem, IFolderCopier folderCopier, ITrash trash, ILogger<ModFolderSwapper> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(folderCopier);
        ArgumentNullException.ThrowIfNull(trash);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _folderCopier = folderCopier;
        _trash = trash;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModFolderSwapResult> SwapAsync(
        string modRoot,
        string targetPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetPath);
        var copyPath = targetPath + SwapSuffixes.Copy;
        var oldPath = targetPath + SwapSuffixes.OldVersion;

        // The folder work is synchronous and can take a while (recursive copies and deletes), so each synchronous
        // phase runs on the thread pool, off the caller's (UI) thread. The phases and their order are unchanged.
        if (await Task.Run(() => RecoverLeftovers(copyPath, oldPath, targetPath), CancellationToken.None).ConfigureAwait(false))
        {
            await TrashLeftoverOldVersionAsync(oldPath).ConfigureAwait(false);
        }

        await CopyNextToTargetAsync(modRoot, copyPath, cancellationToken).ConfigureAwait(false);
        var restored = await Task.Run(
                () => SwapIntoPlace(copyPath, oldPath, targetPath, cancellationToken),
                CancellationToken.None)
            .ConfigureAwait(false);
        if (restored is null)
        {
            return new ModFolderSwapResult([], null);
        }

        await TrashOldVersionAsync(oldPath).ConfigureAwait(false);
        return restored;
    }

    // Leftovers of an earlier interrupted swap of this folder. Returns true when the old version must be trashed.
    private bool RecoverLeftovers(string copyPath, string oldPath, string targetPath)
    {
        DeleteFolder(copyPath);
        if (!_fileSystem.Directory.Exists(oldPath))
        {
            return false;
        }

        if (_fileSystem.Directory.Exists(targetPath))
        {
            return true;
        }

        _fileSystem.Directory.Move(oldPath, targetPath);
        return false;
    }

    // Copies the mod next to the target. A failed or cancelled copy is removed.
    private async Task CopyNextToTargetAsync(string modRoot, string copyPath, CancellationToken cancellationToken)
    {
        var copied = false;
        try
        {
            await _folderCopier.CopyAsync(modRoot, copyPath, cancellationToken: cancellationToken).ConfigureAwait(false);
            copied = true;
        }
        finally
        {
            if (!copied)
            {
                await Task.Run(() => DeleteFolder(copyPath), CancellationToken.None).ConfigureAwait(false);
            }
        }
    }

    // Swaps the copy in. Returns the restored user files, or null when there was no old version (then nothing is left
    // to trash).
    private ModFolderSwapResult? SwapIntoPlace(
        string copyPath,
        string oldPath,
        string targetPath,
        CancellationToken cancellationToken)
    {
        var hadOldVersion = _fileSystem.Directory.Exists(targetPath);
        if (hadOldVersion)
        {
            var movedAside = false;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                _fileSystem.Directory.Move(targetPath, oldPath);
                movedAside = true;
            }
            finally
            {
                if (!movedAside)
                {
                    DeleteFolder(copyPath);
                }
            }
        }

        try
        {
            _fileSystem.Directory.Move(copyPath, targetPath);
        }
        catch (Exception exception)
        {
            RollBack(copyPath, oldPath, targetPath, hadOldVersion, exception);
            throw;
        }

        return hadOldVersion ? RestoreUserFiles(oldPath, targetPath) : null;
    }

    // The new version is in place, so a failure here doesn't fail the install: the files found so far are kept and the
    // reason is returned.
    private ModFolderSwapResult RestoreUserFiles(string oldPath, string targetPath)
    {
        var restored = new List<string>();
        try
        {
            foreach (var file in _fileSystem.Directory.EnumerateFiles(oldPath, "*", SearchOption.AllDirectories))
            {
                RestoreUserFile(oldPath, targetPath, file, restored);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't read {OldPath} for user files to keep in {ModPath}", oldPath, targetPath);
            return new ModFolderSwapResult(restored, exception.Message);
        }

        return new ModFolderSwapResult(restored, null);
    }

    private void RestoreUserFile(string oldPath, string targetPath, string file, List<string> restored)
    {
        var relative = _fileSystem.Path.GetRelativePath(oldPath, file);
        var destination = _fileSystem.Path.Combine(targetPath, relative);
        if (_fileSystem.File.Exists(destination))
        {
            return;
        }

        if (!UserFileExtensions.Contains(_fileSystem.Path.GetExtension(file)))
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Dropped {OldFile}: the new version of {ModPath} doesn't have it", relative, targetPath);
            }

            return;
        }

        try
        {
            _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(destination)!);
            _fileSystem.File.Copy(file, destination);
            restored.Add(relative);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Kept user file {UserFile} in {ModPath}", relative, targetPath);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't keep user file {UserFile} in {ModPath}", relative, targetPath);
        }
    }

    private void RollBack(string copyPath, string oldPath, string targetPath, bool hadOldVersion, Exception cause)
    {
        if (hadOldVersion && !_fileSystem.Directory.Exists(targetPath))
        {
            try
            {
                _fileSystem.Directory.Move(oldPath, targetPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The previous version stays in .qmm-old; the startup cleanup puts it back.
                _logger.LogError(
                    exception,
                    "Couldn't put {OldPath} back after a failed install ({Cause}); it is restored at the next start",
                    oldPath,
                    cause.Message);
            }
        }

        DeleteFolder(copyPath);
    }

    // The swap needs the .qmm-old name, so a leftover that stays stops it before anything is touched.
    private async Task TrashLeftoverOldVersionAsync(string oldPath)
    {
        try
        {
            await _trash.MoveToTrashAsync(oldPath, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is TrashFailedException or IOException or UnauthorizedAccessException)
        {
            throw new IOException(
                $"{oldPath} is left over from an earlier install and couldn't be moved to the trash: {exception.Message}",
                exception);
        }

        if (_fileSystem.Directory.Exists(oldPath))
        {
            throw new IOException(
                $"{oldPath} is left over from an earlier install and couldn't be removed completely. Delete it, then try again.");
        }
    }

    private async Task TrashOldVersionAsync(string oldPath)
    {
        try
        {
            // The new version is in place: the old one goes even if the operation is cancelled now.
            await _trash.MoveToTrashAsync(oldPath, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is TrashFailedException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't trash {OldPath}; it is cleaned up at the next start", oldPath);
        }
    }

    private void DeleteFolder(string path)
    {
        if (!_fileSystem.Directory.Exists(path))
        {
            return;
        }

        try
        {
            _fileSystem.Directory.Delete(path, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't delete {CopyPath}; it is cleaned up at the next start", path);
        }
    }
}