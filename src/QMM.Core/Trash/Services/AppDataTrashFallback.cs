using System.Globalization;
using System.IO.Abstractions;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Time.Abstractions;
using QMM.Core.Trash.Abstractions;

namespace QMM.Core.Trash.Services;

/// <summary>
/// <see cref="ITrashFallback" /> that moves items to <c>&lt;AppData&gt;/trash/&lt;yyyyMMddTHHmmssfffZ&gt;/</c>.
/// </summary>
public sealed class AppDataTrashFallback(IFileSystem fileSystem, IClock clock, IAppDataPaths paths) : ITrashFallback
{
    /// <inheritdoc />
    public string MoveToFallback(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var source = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.GetFullPath(path));
        var isFolder = fileSystem.Directory.Exists(source);
        if (!isFolder && !fileSystem.File.Exists(source))
        {
            throw new FileNotFoundException($"There is nothing to move at {source}.", source);
        }

        var folder = CreateTimestampFolder();
        var target = fileSystem.Path.Combine(folder, fileSystem.Path.GetFileName(source));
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
        var stamp = clock.UtcNow.UtcDateTime.ToString("yyyyMMdd'T'HHmmssfff'Z'", CultureInfo.InvariantCulture);
        var folder = fileSystem.Path.Combine(paths.TrashFolder, stamp);
        for (var suffix = 2; fileSystem.Directory.Exists(folder) || fileSystem.File.Exists(folder); suffix++)
        {
            folder = fileSystem.Path.Combine(
                paths.TrashFolder,
                string.Create(CultureInfo.InvariantCulture, $"{stamp}-{suffix}"));
        }

        fileSystem.Directory.CreateDirectory(folder);
        return folder;
    }

    private void Move(string source, string target, bool isFolder)
    {
        if (isFolder)
        {
            fileSystem.Directory.Move(source, target);
        }
        else
        {
            fileSystem.File.Move(source, target);
        }
    }

    private void CopyThenDelete(string source, string target, bool isFolder)
    {
        if (isFolder)
        {
            CopyFolder(source, target);
            fileSystem.Directory.Delete(source, recursive: true);
        }
        else
        {
            fileSystem.File.Copy(source, target);
            fileSystem.File.Delete(source);
        }
    }

    private void CopyFolder(string source, string target)
    {
        fileSystem.Directory.CreateDirectory(target);
        foreach (var file in fileSystem.Directory.EnumerateFiles(source))
        {
            fileSystem.File.Copy(file, fileSystem.Path.Combine(target, fileSystem.Path.GetFileName(file)));
        }

        foreach (var folder in fileSystem.Directory.EnumerateDirectories(source))
        {
            CopyFolder(folder, fileSystem.Path.Combine(target, fileSystem.Path.GetFileName(folder)));
        }
    }

    private bool Exists(string path) => fileSystem.Directory.Exists(path) || fileSystem.File.Exists(path);
}