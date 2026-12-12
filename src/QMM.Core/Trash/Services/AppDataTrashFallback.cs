using System.Globalization;
using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Time.Abstractions;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Models;

namespace QMM.Core.Trash.Services;

/// <summary>
/// <see cref="ITrashFallback" /> that moves items to <c>&lt;AppData&gt;/trash/&lt;yyyyMMddTHHmmssfffZ&gt;/</c>.
/// </summary>
public sealed class AppDataTrashFallback : ITrashFallback
{
    private readonly IFileSystem _fileSystem;
    private readonly IClock _clock;
    private readonly IAppDataPaths _paths;
    private readonly IFreePathFinder _freePathFinder;
    private readonly IFolderCopier _folderCopier;
    private readonly ILogger<AppDataTrashFallback> _logger;

    public AppDataTrashFallback(
        IFileSystem fileSystem,
        IClock clock,
        IAppDataPaths paths,
        IFreePathFinder freePathFinder,
        IFolderCopier folderCopier,
        ILogger<AppDataTrashFallback> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(freePathFinder);
        ArgumentNullException.ThrowIfNull(folderCopier);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _clock = clock;
        _paths = paths;
        _freePathFinder = freePathFinder;
        _folderCopier = folderCopier;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<TrashFallbackMove> MoveToFallbackAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        cancellationToken.ThrowIfCancellationRequested();

        // A copy across volumes can take long, so keep the whole move off the caller's (UI) thread.
        return Task.Run(() => MoveOnPoolAsync(path, cancellationToken), cancellationToken);
    }

    private async Task<TrashFallbackMove> MoveOnPoolAsync(string path, CancellationToken cancellationToken)
    {
        var source = _fileSystem.Path.TrimEndingDirectorySeparator(_fileSystem.Path.GetFullPath(path));
        var isFolder = _fileSystem.Directory.Exists(source);
        if (!isFolder && !_fileSystem.File.Exists(source))
        {
            throw new FileNotFoundException($"There is nothing to move at {source}.", source);
        }

        var folder = CreateTimestampFolder();
        var target = _fileSystem.Path.Combine(folder, _fileSystem.Path.GetFileName(source));
        bool moved;
        var tried = false;
        try
        {
            moved = TryMove(source, target, isFolder);
            tried = true;
        }
        finally
        {
            if (!tried)
            {
                RemoveEmptyTimestampFolder(folder, target);
            }
        }

        if (moved)
        {
            return new TrashFallbackMove(target, null);
        }

        // Most likely another volume, where a move isn't possible: copy, then delete the original.
        var warning = await CopyThenDeleteAsync(source, folder, target, isFolder, cancellationToken).ConfigureAwait(false);
        return new TrashFallbackMove(target, warning);
    }

    private string CreateTimestampFolder()
    {
        var stamp = _clock.UtcNow.UtcDateTime.ToString("yyyyMMdd'T'HHmmssfff'Z'", CultureInfo.InvariantCulture);
        // The first retry is "-2": the stamp alone counts as the first.
        var folder = _freePathFinder.Find(attempt => _fileSystem.Path.Combine(
            _paths.TrashFolder,
            attempt == 0 ? stamp : string.Create(CultureInfo.InvariantCulture, $"{stamp}-{attempt + 1}")));

        _fileSystem.Directory.CreateDirectory(folder);
        return folder;
    }

    // False when the move failed and left the source where it was, with nothing at the target.
    private bool TryMove(string source, string target, bool isFolder)
    {
        try
        {
            if (isFolder)
            {
                _fileSystem.Directory.Move(source, target);
            }
            else
            {
                _fileSystem.File.Move(source, target);
            }

            return true;
        }
        catch (IOException) when (Exists(source) && !Exists(target))
        {
            return false;
        }
    }

    // The original is deleted only after the copy is complete. A cancelled or failed copy is removed with its new
    // timestamp folder, so no half copy is left behind. Once the copy is complete the item counts as trashed: an
    // original that can't be deleted (fully) is logged and returned as a warning for the user.
    private async Task<string?> CopyThenDeleteAsync(string source, string timestampFolder, string target, bool isFolder, CancellationToken cancellationToken)
    {
        var copied = false;
        try
        {
            if (isFolder)
            {
                await _folderCopier.CopyAsync(source, target, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            else
            {
                _fileSystem.File.Copy(source, target);
            }

            cancellationToken.ThrowIfCancellationRequested();
            copied = true;
        }
        finally
        {
            if (!copied)
            {
                RemovePartialCopy(timestampFolder);
            }
        }

        try
        {
            if (isFolder)
            {
                _fileSystem.Directory.Delete(source, recursive: true);
            }
            else
            {
                _fileSystem.File.Delete(source);
            }

            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Copied {Path} to {TrashPath}, but couldn't delete the original", source, target);
            return $"{source} was copied to {target}, but the original couldn't be deleted ({exception.Message}). "
                + "Delete what is left of it by hand.";
        }
    }

    // Runs while a cancellation or a copy failure propagates: a failure here is logged, so it can't replace that
    // exception.
    private void RemovePartialCopy(string timestampFolder)
    {
        try
        {
            _fileSystem.Directory.Delete(timestampFolder, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't remove the partial copy in {TrashFolder}", timestampFolder);
        }
    }

    // Runs while a failed move propagates. The folder is removed only when the move left nothing in it; a failure here
    // is logged, so it can't replace the move's exception.
    private void RemoveEmptyTimestampFolder(string timestampFolder, string target)
    {
        if (Exists(target))
        {
            return;
        }

        try
        {
            _fileSystem.Directory.Delete(timestampFolder, recursive: false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't remove the empty trash folder {TrashFolder}", timestampFolder);
        }
    }

    private bool Exists(string path) => _fileSystem.Directory.Exists(path) || _fileSystem.File.Exists(path);
}