using System.Globalization;
using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Time.Abstractions;
using QMM.Core.Trash.Abstractions;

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
    private readonly ILogger<AppDataTrashFallback> _logger;

    public AppDataTrashFallback(
        IFileSystem fileSystem,
        IClock clock,
        IAppDataPaths paths,
        IFreePathFinder freePathFinder,
        ILogger<AppDataTrashFallback> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(freePathFinder);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _clock = clock;
        _paths = paths;
        _freePathFinder = freePathFinder;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<string> MoveToFallbackAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        cancellationToken.ThrowIfCancellationRequested();

        // A copy across volumes can take long, so keep the whole move off the caller's (UI) thread.
        return Task.Run(() => MoveToFallback(path, cancellationToken), cancellationToken);
    }

    private string MoveToFallback(string path, CancellationToken cancellationToken)
    {
        var source = _fileSystem.Path.TrimEndingDirectorySeparator(_fileSystem.Path.GetFullPath(path));
        var isFolder = _fileSystem.Directory.Exists(source);
        if (!isFolder && !_fileSystem.File.Exists(source))
        {
            throw new FileNotFoundException($"There is nothing to move at {source}.", source);
        }

        var folder = CreateTimestampFolder();
        var target = _fileSystem.Path.Combine(folder, _fileSystem.Path.GetFileName(source));
        try
        {
            Move(source, target, isFolder);
        }
        catch (IOException) when (Exists(source) && !Exists(target))
        {
            // Most likely another volume, where a move isn't possible: copy, then delete the original.
            CopyThenDelete(source, folder, target, isFolder, cancellationToken);
        }

        return target;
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

    private void Move(string source, string target, bool isFolder)
    {
        if (isFolder)
        {
            _fileSystem.Directory.Move(source, target);
        }
        else
        {
            _fileSystem.File.Move(source, target);
        }
    }

    // The original is deleted only after the copy is complete. A cancelled or failed copy is removed with its new
    // timestamp folder, so neither a half copy nor a half-deleted original is left behind.
    private void CopyThenDelete(string source, string timestampFolder, string target, bool isFolder, CancellationToken cancellationToken)
    {
        try
        {
            if (isFolder)
            {
                CopyFolder(source, target, cancellationToken);
            }
            else
            {
                _fileSystem.File.Copy(source, target);
            }

            cancellationToken.ThrowIfCancellationRequested();
        }
        catch
        {
            RemovePartialCopy(timestampFolder);
            throw;
        }

        if (isFolder)
        {
            _fileSystem.Directory.Delete(source, recursive: true);
        }
        else
        {
            _fileSystem.File.Delete(source);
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

    private void CopyFolder(string source, string target, CancellationToken cancellationToken)
    {
        _fileSystem.Directory.CreateDirectory(target);
        foreach (var file in _fileSystem.Directory.EnumerateFiles(source))
        {
            cancellationToken.ThrowIfCancellationRequested();
            _fileSystem.File.Copy(file, _fileSystem.Path.Combine(target, _fileSystem.Path.GetFileName(file)));
        }

        foreach (var folder in _fileSystem.Directory.EnumerateDirectories(source))
        {
            CopyFolder(folder, _fileSystem.Path.Combine(target, _fileSystem.Path.GetFileName(folder)), cancellationToken);
        }
    }

    private bool Exists(string path) => _fileSystem.Directory.Exists(path) || _fileSystem.File.Exists(path);
}