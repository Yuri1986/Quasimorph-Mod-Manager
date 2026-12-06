using System.Globalization;
using System.IO.Abstractions;

using QMM.Core.AppData.Abstractions;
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

    public AppDataTrashFallback(IFileSystem fileSystem, IClock clock, IAppDataPaths paths)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(paths);
        _fileSystem = fileSystem;
        _clock = clock;
        _paths = paths;
    }

    /// <inheritdoc />
    public string MoveToFallback(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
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
            CopyThenDelete(source, target, isFolder);
        }

        return target;
    }

    private string CreateTimestampFolder()
    {
        var stamp = _clock.UtcNow.UtcDateTime.ToString("yyyyMMdd'T'HHmmssfff'Z'", CultureInfo.InvariantCulture);
        var folder = _fileSystem.Path.Combine(_paths.TrashFolder, stamp);
        for (var suffix = 2; _fileSystem.Directory.Exists(folder) || _fileSystem.File.Exists(folder); suffix++)
        {
            folder = _fileSystem.Path.Combine(
                _paths.TrashFolder,
                string.Create(CultureInfo.InvariantCulture, $"{stamp}-{suffix}"));
        }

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

    private void CopyThenDelete(string source, string target, bool isFolder)
    {
        if (isFolder)
        {
            CopyFolder(source, target);
            _fileSystem.Directory.Delete(source, recursive: true);
        }
        else
        {
            _fileSystem.File.Copy(source, target);
            _fileSystem.File.Delete(source);
        }
    }

    private void CopyFolder(string source, string target)
    {
        _fileSystem.Directory.CreateDirectory(target);
        foreach (var file in _fileSystem.Directory.EnumerateFiles(source))
        {
            _fileSystem.File.Copy(file, _fileSystem.Path.Combine(target, _fileSystem.Path.GetFileName(file)));
        }

        foreach (var folder in _fileSystem.Directory.EnumerateDirectories(source))
        {
            CopyFolder(folder, _fileSystem.Path.Combine(target, _fileSystem.Path.GetFileName(folder)));
        }
    }

    private bool Exists(string path) => _fileSystem.Directory.Exists(path) || _fileSystem.File.Exists(path);
}