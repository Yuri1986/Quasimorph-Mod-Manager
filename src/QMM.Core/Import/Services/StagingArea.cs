using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Import.Abstractions;
using QMM.Core.Storage.Abstractions;

namespace QMM.Core.Import.Services;

/// <summary>
/// <see cref="IStagingArea" /> under <see cref="IAppDataPaths.StagingFolder" />.
/// </summary>
public sealed class StagingArea : IStagingArea
{
    private readonly IFileSystem _fileSystem;
    private readonly IAppDataPaths _paths;
    private readonly IPathContainment _containment;
    private readonly ILogger<StagingArea> _logger;

    public StagingArea(IFileSystem fileSystem, IAppDataPaths paths, IPathContainment containment, ILogger<StagingArea> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(containment);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _paths = paths;
        _containment = containment;
        _logger = logger;
    }

    /// <inheritdoc />
    public string CreateFolder()
    {
        var folder = _fileSystem.Path.Combine(_paths.StagingFolder, Guid.NewGuid().ToString("N"));
        _fileSystem.Directory.CreateDirectory(folder);
        return folder;
    }

    /// <inheritdoc />
    public Task DeleteFolderAsync(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        var staging = _fileSystem.Path.TrimEndingDirectorySeparator(_fileSystem.Path.GetFullPath(_paths.StagingFolder));
        var full = _fileSystem.Path.GetFullPath(folder);
        if (!_containment.IsInside(staging, full))
        {
            throw new ArgumentException($"{folder} isn't inside the staging folder {staging}.", nameof(folder));
        }

        // A recursive delete of an extracted mod can take a while, so keep it off the caller's (UI) thread.
        return Task.Run(() => Delete(full));
    }

    private void Delete(string full)
    {
        try
        {
            if (_fileSystem.Directory.Exists(full))
            {
                _fileSystem.Directory.Delete(full, recursive: true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't delete the staging folder {StagingFolder}", full);
        }
    }
}