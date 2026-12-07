using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;

namespace QMM.Core.Installation.Services;

/// <summary>
/// <see cref="IInstallLeftoverCleaner" /> on <see cref="IFileSystem" /> and <see cref="ITrash" />.
/// </summary>
public sealed class InstallLeftoverCleaner : IInstallLeftoverCleaner
{
    private readonly IFileSystem _fileSystem;
    private readonly ITrash _trash;
    private readonly ILogger<InstallLeftoverCleaner> _logger;

    public InstallLeftoverCleaner(IFileSystem fileSystem, ITrash trash, ILogger<InstallLeftoverCleaner> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(trash);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _trash = trash;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<LeftoverCleanupResult> CleanAsync(string modsFolder, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modsFolder);
        var deleted = new List<string>();
        var trashed = new List<string>();
        var restored = new List<string>();
        var failures = new List<string>();
        if (!_fileSystem.Directory.Exists(modsFolder))
        {
            return new LeftoverCleanupResult(deleted, trashed, restored, failures);
        }

        // The folder work is synchronous (listing, recursive deletes), so it runs on the thread pool, off the caller's
        // (UI) thread.
        var leftovers = await Task.Run(() => FindLeftovers(modsFolder), CancellationToken.None).ConfigureAwait(false);
        foreach (var name in leftovers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = _fileSystem.Path.Combine(modsFolder, name);
            try
            {
                if (name.EndsWith(SwapSuffixes.Copy, StringComparison.OrdinalIgnoreCase))
                {
                    await Task.Run(() => _fileSystem.Directory.Delete(path, recursive: true), CancellationToken.None).ConfigureAwait(false);
                    deleted.Add(name);
                    continue;
                }

                var modPath = path[..^SwapSuffixes.OldVersion.Length];
                if (_fileSystem.Directory.Exists(modPath))
                {
                    await _trash.MoveToTrashAsync(path, cancellationToken).ConfigureAwait(false);
                    trashed.Add(name);
                }
                else
                {
                    _fileSystem.Directory.Move(path, modPath);
                    restored.Add(_fileSystem.Path.GetFileName(modPath));
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or TrashFailedException)
            {
                _logger.LogWarning(exception, "Couldn't clean up {LeftoverPath}", path);
                failures.Add($"{name}: {exception.Message}");
            }
        }

        if (leftovers.Count > 0 && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Cleaned up install leftovers in {ModsFolder}: {DeletedCount} copies deleted, {TrashedCount} old versions trashed, {RestoredCount} folders restored",
                modsFolder,
                deleted.Count,
                trashed.Count,
                restored.Count);
        }

        return new LeftoverCleanupResult(deleted, trashed, restored, failures);
    }

    private List<string> FindLeftovers(string modsFolder) =>
        [.. _fileSystem.Directory.EnumerateDirectories(modsFolder)
            .Select(_fileSystem.Path.GetFileName)
            .OfType<string>()
            .Where(name => name.EndsWith(SwapSuffixes.Copy, StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(SwapSuffixes.OldVersion, StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)];
}