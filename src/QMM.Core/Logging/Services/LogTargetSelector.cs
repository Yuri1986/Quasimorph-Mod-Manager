using System.IO.Abstractions;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;
using QMM.Core.Settings.Abstractions;

namespace QMM.Core.Logging.Services;

/// <summary>
/// <see cref="ILogTargetSelector" /> that tries the Log folder setting, then <c>&lt;AppData&gt;/logs</c>.
/// </summary>
public sealed class LogTargetSelector : ILogTargetSelector
{
    private readonly IFileSystem _fileSystem;
    private readonly IAppDataPaths _paths;
    private readonly IWriteAccessProbe _probe;
    private readonly IAppDataLocation _location;

    public LogTargetSelector(IFileSystem fileSystem, IAppDataPaths paths, IWriteAccessProbe probe, IAppDataLocation location)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(probe);
        ArgumentNullException.ThrowIfNull(location);
        _fileSystem = fileSystem;
        _paths = paths;
        _probe = probe;
        _location = location;
    }

    /// <inheritdoc />
    public LogTarget Select(string? configuredFolder)
    {
        var fallback = _paths.LogsFolder;
        var configured = string.IsNullOrWhiteSpace(configuredFolder) ? fallback : configuredFolder;
        return TryPrepare(configured)
            ? new LogTarget(configured, LogTargetStatus.Configured, null)
            : !PathsEqual(configured, fallback) && TryPrepare(fallback)
            ? new LogTarget(
                fallback,
                LogTargetStatus.Fallback,
                $"Log folder {configured} can't be written; logging to {fallback}")
            : new LogTarget(null, LogTargetStatus.None, $"Log folder {configured} can't be written; no log file");
    }

    private bool TryPrepare(string folder)
    {
        if (!_fileSystem.Path.IsPathFullyQualified(folder))
        {
            return false;
        }

        try
        {
            _fileSystem.Directory.CreateDirectory(folder);
            return _probe.CanWrite(folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                              or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    private bool PathsEqual(string first, string second) =>
        string.Equals(
            _fileSystem.Path.GetFullPath(first).TrimEnd(_fileSystem.Path.DirectorySeparatorChar),
            _fileSystem.Path.GetFullPath(second).TrimEnd(_fileSystem.Path.DirectorySeparatorChar),
            _location.PathComparison);
}