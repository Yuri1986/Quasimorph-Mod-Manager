using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;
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
    private readonly ITrash _trash;
    private readonly ILogger<ModFolderSwapper> _logger;

    public ModFolderSwapper(IFileSystem fileSystem, ITrash trash, ILogger<ModFolderSwapper> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(trash);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _trash = trash;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> SwapAsync(
        string modRoot,
        string targetPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetPath);
        var copyPath = targetPath + SwapSuffixes.Copy;
        var oldPath = targetPath + SwapSuffixes.OldVersion;

        // Leftovers of an earlier interrupted swap of this folder.
        DeleteFolder(copyPath);
        if (_fileSystem.Directory.Exists(oldPath))
        {
            if (_fileSystem.Directory.Exists(targetPath))
            {
                await TrashOldVersionAsync(oldPath);
            }
            else
            {
                _fileSystem.Directory.Move(oldPath, targetPath);
            }
        }

        try
        {
            CopyFolder(modRoot, copyPath, cancellationToken);
        }
        catch
        {
            DeleteFolder(copyPath);
            throw;
        }

        var hadOldVersion = _fileSystem.Directory.Exists(targetPath);
        if (hadOldVersion)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                _fileSystem.Directory.Move(targetPath, oldPath);
            }
            catch
            {
                DeleteFolder(copyPath);
                throw;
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

        if (!hadOldVersion)
        {
            return [];
        }

        var restored = RestoreUserFiles(oldPath, targetPath);
        await TrashOldVersionAsync(oldPath);
        return restored;
    }

    private void CopyFolder(string source, string destination, CancellationToken cancellationToken)
    {
        _fileSystem.Directory.CreateDirectory(destination);
        foreach (var file in _fileSystem.Directory.EnumerateFiles(source))
        {
            cancellationToken.ThrowIfCancellationRequested();
            _fileSystem.File.Copy(file, _fileSystem.Path.Combine(destination, _fileSystem.Path.GetFileName(file)));
        }

        foreach (var folder in _fileSystem.Directory.EnumerateDirectories(source))
        {
            CopyFolder(folder, _fileSystem.Path.Combine(destination, _fileSystem.Path.GetFileName(folder)), cancellationToken);
        }
    }

    private List<string> RestoreUserFiles(string oldPath, string targetPath)
    {
        var restored = new List<string>();
        foreach (var file in _fileSystem.Directory.EnumerateFiles(oldPath, "*", SearchOption.AllDirectories))
        {
            var relative = _fileSystem.Path.GetRelativePath(oldPath, file);
            var destination = _fileSystem.Path.Combine(targetPath, relative);
            if (_fileSystem.File.Exists(destination))
            {
                continue;
            }

            if (!UserFileExtensions.Contains(_fileSystem.Path.GetExtension(file)))
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Dropped {OldFile}: the new version of {ModPath} doesn't have it", relative, targetPath);
                }

                continue;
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

        return restored;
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

    private async Task TrashOldVersionAsync(string oldPath)
    {
        try
        {
            // The new version is in place: the old one goes even if the operation is cancelled now.
            await _trash.MoveToTrashAsync(oldPath, CancellationToken.None);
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