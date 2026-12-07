using System.IO.Abstractions;

using QMM.Core.Storage.Abstractions;

namespace QMM.Core.Storage.Services;

/// <summary>
/// <see cref="ICaseInsensitiveFileFinder" /> on <see cref="IFileSystem" />.
/// </summary>
public sealed class CaseInsensitiveFileFinder : ICaseInsensitiveFileFinder
{
    private readonly IFileSystem _fileSystem;

    public CaseInsensitiveFileFinder(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public string? Find(string folder, string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        var exact = _fileSystem.Path.Combine(folder, fileName);
        return _fileSystem.File.Exists(exact)
            ? exact
            : _fileSystem.Directory.EnumerateFiles(folder)
                .Where(file => string.Equals(_fileSystem.Path.GetFileName(file), fileName, StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.Ordinal)
                .FirstOrDefault();
    }
}