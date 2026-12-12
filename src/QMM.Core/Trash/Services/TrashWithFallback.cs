using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;
using QMM.Core.Trash.Models;

namespace QMM.Core.Trash.Services;

/// <summary>
/// <see cref="ITrash" /> that tries each registered <see cref="ISystemTrash" /> in order, then the
/// <see cref="ITrashFallback" />. Using the fallback is logged as a warning with why each system trash failed.
/// </summary>
public sealed class TrashWithFallback : ITrash
{
    private readonly IEnumerable<ISystemTrash> _systemTrashes;
    private readonly ITrashFallback _fallback;
    private readonly IFileSystem _fileSystem;
    private readonly ILogger<TrashWithFallback> _logger;

    public TrashWithFallback(
        IEnumerable<ISystemTrash> systemTrashes,
        ITrashFallback fallback,
        IFileSystem fileSystem,
        ILogger<TrashWithFallback> logger)
    {
        ArgumentNullException.ThrowIfNull(systemTrashes);
        ArgumentNullException.ThrowIfNull(fallback);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(logger);
        _systemTrashes = systemTrashes;
        _fallback = fallback;
        _fileSystem = fileSystem;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<TrashResult> MoveToTrashAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = _fileSystem.Path.GetFullPath(path);
        if (!Exists(fullPath))
        {
            throw new FileNotFoundException($"There is nothing to trash at {fullPath}.", fullPath);
        }

        var failures = new List<string>();
        foreach (var systemTrash in _systemTrashes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await systemTrash.MoveToTrashAsync(fullPath, cancellationToken).ConfigureAwait(false);
                return new TrashResult(TrashDestination.SystemTrash, null, failures, null);
            }
            catch (SystemTrashException exception)
            {
                failures.Add($"{systemTrash.Name}: {exception.Message}");
            }

            // A trash may have moved the item and still reported an error.
            if (!Exists(fullPath))
            {
                return new TrashResult(TrashDestination.SystemTrash, null, failures, null);
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var moved = await _fallback.MoveToFallbackAsync(fullPath, cancellationToken).ConfigureAwait(false);
            _logger.LogWarning(
                "No system trash took {Path}, so it was moved to {FallbackPath}. {SystemTrashFailures}",
                fullPath,
                moved.Path,
                failures.Count == 0 ? "No system trash is available." : string.Join("; ", failures));
            return new TrashResult(TrashDestination.FallbackFolder, moved.Path, failures, moved.Warning);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            failures.Add($"fallback folder: {exception.Message}");
            throw new TrashFailedException(
                $"Couldn't move {fullPath} to the trash. {string.Join(" ", failures)}",
                exception);
        }
    }

    private bool Exists(string path) => _fileSystem.Directory.Exists(path) || _fileSystem.File.Exists(path);
}