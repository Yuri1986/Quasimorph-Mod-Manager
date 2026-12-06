using System.IO.Abstractions;

using QMM.Core.Storage.Abstractions;

namespace QMM.Core.Storage.Services;

/// <summary>
/// <see cref="IFreePathFinder" /> on <see cref="IFileSystem" />.
/// </summary>
public sealed class FreePathFinder : IFreePathFinder
{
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
        for (var attempt = 0; ; attempt++)
        {
            var path = pathForAttempt(attempt);
            if (!_fileSystem.File.Exists(path) && !_fileSystem.Directory.Exists(path))
            {
                return path;
            }
        }
    }
}