using System.IO.Abstractions;

using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;
using QMM.Core.Trash.Models;

namespace QMM.Core.Trash.Services;

/// <summary>
/// <see cref="ITrash" /> that tries each registered <see cref="ISystemTrash" /> in order, then the
/// <see cref="ITrashFallback" />.
/// </summary>
public sealed class TrashWithFallback(
    IEnumerable<ISystemTrash> systemTrashes,
    ITrashFallback fallback,
    IFileSystem fileSystem) : ITrash
{
    /// <inheritdoc />
    public async Task<TrashResult> MoveToTrashAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = fileSystem.Path.GetFullPath(path);
        if (!Exists(fullPath))
        {
            throw new FileNotFoundException($"There is nothing to trash at {fullPath}.", fullPath);
        }

        var failures = new List<string>();
        foreach (var systemTrash in systemTrashes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await systemTrash.MoveToTrashAsync(fullPath, cancellationToken);
                return new TrashResult(TrashDestination.SystemTrash, null, failures);
            }
            catch (SystemTrashException exception)
            {
                failures.Add($"{systemTrash.Name}: {exception.Message}");
            }

            // A trash may have moved the item and still reported an error.
            if (!Exists(fullPath))
            {
                return new TrashResult(TrashDestination.SystemTrash, null, failures);
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var newPath = fallback.MoveToFallback(fullPath);
            return new TrashResult(TrashDestination.FallbackFolder, newPath, failures);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            failures.Add($"fallback folder: {exception.Message}");
            throw new TrashFailedException(
                $"Couldn't move {fullPath} to the trash. {string.Join(" ", failures)}",
                exception);
        }
    }

    private bool Exists(string path) => fileSystem.Directory.Exists(path) || fileSystem.File.Exists(path);
}