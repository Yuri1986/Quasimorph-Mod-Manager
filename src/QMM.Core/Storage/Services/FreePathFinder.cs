using System.IO.Abstractions;

using QMM.Core.Storage.Abstractions;

namespace QMM.Core.Storage.Services;

/// <summary>
/// <see cref="IFreePathFinder" /> on <see cref="IFileSystem" />.
/// </summary>
public sealed class FreePathFinder : IFreePathFinder
{
    /// <summary>
    /// How many paths are tried before giving up, so a sequence that never changes can't loop forever.
    /// </summary>
    public const int MaxAttempts = 10_000;

    private readonly IFileSystem _fileSystem;

    public FreePathFinder(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public string Find(Func<int, string> pathForAttempt)
    {
        ArgumentNullException.ThrowIfNull(pathForAttempt);
        string? path = null;
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            path = pathForAttempt(attempt);
            if (!_fileSystem.File.Exists(path) && !_fileSystem.Directory.Exists(path))
            {
                return path;
            }
        }

        throw new IOException($"No free name was found after {MaxAttempts} tries; the last one was {path}.");
    }
}