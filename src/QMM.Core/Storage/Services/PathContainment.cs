using System.IO.Abstractions;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Storage.Abstractions;

namespace QMM.Core.Storage.Services;

/// <summary>
/// <see cref="IPathContainment" /> on <see cref="IFileSystem" />, with the OS's case rule from
/// <see cref="IAppDataLocation.PathComparison" />.
/// </summary>
public sealed class PathContainment : IPathContainment
{
    private readonly IFileSystem _fileSystem;
    private readonly StringComparison _osComparison;

    public PathContainment(IFileSystem fileSystem, IAppDataLocation location)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(location);
        _fileSystem = fileSystem;
        _osComparison = location.PathComparison;
    }

    /// <inheritdoc />
    public bool IsInside(string folder, string path)
    {
        var (root, full) = Normalize(folder, path);
        return full.Length > root.Length && full.StartsWith(WithSeparator(root), _osComparison);
    }

    /// <inheritdoc />
    public bool IsAtOrInsideExactly(string folder, string path)
    {
        var (root, full) = Normalize(folder, path);
        return string.Equals(full, root, StringComparison.Ordinal)
            || full.StartsWith(WithSeparator(root), StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public bool IsSame(string first, string second)
    {
        var (one, other) = Normalize(first, second);
        return string.Equals(one, other, _osComparison);
    }

    private (string Root, string Full) Normalize(string folder, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return (Trim(folder), Trim(path));
    }

    // A root folder ("/", "C:\") keeps its separator when trimmed, so it gets no second one.
    private string WithSeparator(string root) =>
        _fileSystem.Path.EndsInDirectorySeparator(root) ? root : root + _fileSystem.Path.DirectorySeparatorChar;

    private string Trim(string path) => _fileSystem.Path.TrimEndingDirectorySeparator(_fileSystem.Path.GetFullPath(path));
}