using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.GameDetection.Models;
using QMM.Platform.Shared.GameDetection.Models;

namespace QMM.Platform.Shared.GameDetection.Services;

/// <summary>
/// Runs a locator's sources in order and keeps the proposed folders that exist, without duplicates. A source that
/// throws is logged as one warning and contributes nothing, so detection never surfaces an exception to the user. The
/// sources run on the thread pool, never on the caller's thread.
/// </summary>
public abstract class FolderLocatorBase
{
    private readonly ILogger _logger;
    private readonly StringComparer _pathComparer;

    protected FolderLocatorBase(IFileSystem fileSystem, IAppDataLocation location, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
        FileSystem = fileSystem;

        // Duplicates are removed the way the OS compares paths: case-insensitive on Windows, ordinal on Linux.
        _pathComparer = StringComparer.FromComparison(location.PathComparison);
    }

    /// <summary>
    /// The file system the locator checks folders on.
    /// </summary>
    protected IFileSystem FileSystem { get; }

    /// <summary>
    /// Wraps a synchronous source.
    /// </summary>
    protected static CandidateSource Source(string name, Func<IEnumerable<DetectedFolder>> find) =>
        new(name, _ => Task.FromResult(find()));

    /// <summary>
    /// Runs <paramref name="sources" /> in order and returns the existing folders they propose.
    /// </summary>
    protected async Task<IReadOnlyList<DetectedFolder>> CollectAsync(
        IEnumerable<CandidateSource> sources,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sources);

        // Many sources are synchronous (registry reads, Directory.Exists on every fixed drive), so the whole run goes
        // to the thread pool: the caller is often the UI thread, waiting to show the first-run wizard.
        return await Task.Run(() => CollectOnPoolAsync(sources, cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<DetectedFolder>> CollectOnPoolAsync(
        IEnumerable<CandidateSource> sources,
        CancellationToken cancellationToken)
    {
        var seen = new HashSet<string>(_pathComparer);
        var found = new List<DetectedFolder>();
        foreach (var source in sources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            IEnumerable<DetectedFolder> proposed;
            try
            {
                proposed = [.. (await source.FindAsync(cancellationToken).ConfigureAwait(false))];
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning(exception, "Game detection source {Source} failed", source.Name);
                continue;
            }

            foreach (var candidate in proposed)
            {
                if (TryNormalize(candidate.Path) is { } path && FileSystem.Directory.Exists(path) && seen.Add(path))
                {
                    if (_logger.IsEnabled(LogLevel.Debug))
                    {
                        _logger.LogDebug("Detected {Folder} from {Source}", path, candidate.Source);
                    }

                    found.Add(candidate with { Path = path });
                }
            }
        }

        return found;
    }

    private string? TryNormalize(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !FileSystem.Path.IsPathFullyQualified(path))
        {
            return null;
        }

        var full = FileSystem.Path.GetFullPath(path);
        return FileSystem.Path.GetPathRoot(full) == full ? full : FileSystem.Path.TrimEndingDirectorySeparator(full);
    }
}