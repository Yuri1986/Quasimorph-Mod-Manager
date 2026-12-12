using System.IO.Abstractions;

using QMM.Core.Archives.Abstractions;
using QMM.Core.Archives.Exceptions;
using QMM.Core.Storage.Abstractions;

namespace QMM.Core.Archives.Services;

/// <summary>
/// <see cref="IArchiveEntryPathResolver" /> on <see cref="IFileSystem" />: normalizes the separators, refuses absolute
/// and drive names, then checks that the full path stays under the destination.
/// </summary>
public sealed class ArchiveEntryPathResolver : IArchiveEntryPathResolver
{
    private readonly IFileSystem _fileSystem;
    private readonly IPathContainment _containment;

    public ArchiveEntryPathResolver(IFileSystem fileSystem, IPathContainment containment)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(containment);
        _fileSystem = fileSystem;
        _containment = containment;
    }

    /// <inheritdoc />
    public string Resolve(string destinationFolder, string entryName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationFolder);
        if (string.IsNullOrEmpty(entryName) || entryName.Contains('\0', StringComparison.Ordinal))
        {
            throw Unsafe(entryName ?? string.Empty, "has no usable name");
        }

        if (entryName.Contains(':', StringComparison.Ordinal))
        {
            throw Unsafe(entryName, "contains ':' (a drive or a Windows stream name)");
        }

        var normalized = entryName.Replace('\\', '/');
        if (normalized.StartsWith('/'))
        {
            throw Unsafe(entryName, "is an absolute path");
        }

        var root = _fileSystem.Path.TrimEndingDirectorySeparator(_fileSystem.Path.GetFullPath(destinationFolder));
        var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var full = _fileSystem.Path.GetFullPath(_fileSystem.Path.Combine([root, .. parts]));
        var trimmed = _fileSystem.Path.TrimEndingDirectorySeparator(full);
        // Exact on every OS: a name that only matches the destination by the OS's case rule is refused.
        return _containment.IsAtOrInsideExactly(root, trimmed)
            ? trimmed
            : throw Unsafe(entryName, "points outside the extraction folder");
    }

    /// <inheritdoc />
    public bool IsExtractedAsItself(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        // The characters Resolve refuses (':', NUL) or reads as separators ('/', '\').
        return name is not ("" or "." or "..") && name.IndexOfAny(['/', '\\', ':', '\0']) < 0;
    }

    private static ArchiveExtractionException Unsafe(string entryName, string reason) =>
        new($"The archive was rejected: its entry \"{entryName}\" {reason}.");
}