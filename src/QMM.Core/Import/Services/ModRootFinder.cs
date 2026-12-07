using System.IO.Abstractions;

using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Import.Services;

/// <summary>
/// <see cref="IModRootFinder" /> on <see cref="IFileSystem" /> and the manifest parser. Folders are visited in ordinal
/// order, and links to folders are not followed. The search runs on the thread pool.
/// </summary>
public sealed class ModRootFinder : IModRootFinder
{
    private readonly IFileSystem _fileSystem;
    private readonly IModManifestReader _manifestReader;

    public ModRootFinder(IFileSystem fileSystem, IModManifestReader manifestReader)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(manifestReader);
        _fileSystem = fileSystem;
        _manifestReader = manifestReader;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FoundModRoot>> FindAsync(string folder, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        var found = new List<FoundModRoot>();

        // Listing folders is synchronous, so the search runs on the thread pool, off the caller's (UI) thread.
        await Task.Run(() => VisitAsync(folder, folder, found, cancellationToken), cancellationToken).ConfigureAwait(false);
        return [.. found.OrderBy(root => root.RelativePath, StringComparer.Ordinal)];
    }

    private async Task VisitAsync(string top, string folder, List<FoundModRoot> found, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var file = await _manifestReader.ReadAsync(folder, cancellationToken).ConfigureAwait(false);
        if (file.Found)
        {
            var relative = _fileSystem.Path.GetRelativePath(top, folder).Replace('\\', '/');
            var manifest = file.ReadError is { } exception
                ? new ManifestReadResult(ManifestStatus.Invalid, null, $"it couldn't be read: {exception.Message}")
                : file.Manifest!;
            found.Add(new FoundModRoot(folder, relative, manifest));
            return;
        }

        foreach (var subfolder in _fileSystem.Directory.EnumerateDirectories(folder).Order(StringComparer.Ordinal))
        {
            if (_fileSystem.DirectoryInfo.New(subfolder).LinkTarget is null)
            {
                await VisitAsync(top, subfolder, found, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}