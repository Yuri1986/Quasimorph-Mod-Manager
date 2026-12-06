using System.IO.Abstractions;

using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Import.Services;

/// <summary>
/// <see cref="IModRootFinder" /> on <see cref="IFileSystem" /> and the manifest parser. Folders are visited in ordinal
/// order, and links to folders are not followed.
/// </summary>
public sealed class ModRootFinder : IModRootFinder
{
    private const string ManifestFileName = "modmanifest.json";

    private readonly IFileSystem _fileSystem;
    private readonly IModManifestParser _parser;

    public ModRootFinder(IFileSystem fileSystem, IModManifestParser parser)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(parser);
        _fileSystem = fileSystem;
        _parser = parser;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FoundModRoot>> FindAsync(string folder, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        var found = new List<FoundModRoot>();
        await VisitAsync(folder, folder, found, cancellationToken).ConfigureAwait(false);
        return [.. found.OrderBy(root => root.RelativePath, StringComparer.Ordinal)];
    }

    private async Task VisitAsync(string top, string folder, List<FoundModRoot> found, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var manifest = _fileSystem.Directory.EnumerateFiles(folder)
            .Where(file => string.Equals(_fileSystem.Path.GetFileName(file), ManifestFileName, StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .FirstOrDefault();
        if (manifest is not null)
        {
            var relative = _fileSystem.Path.GetRelativePath(top, folder).Replace('\\', '/');
            found.Add(new FoundModRoot(folder, relative, await ReadAsync(manifest, cancellationToken).ConfigureAwait(false)));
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

    private async Task<ManifestReadResult> ReadAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            return _parser.Parse(await _fileSystem.File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new ManifestReadResult(ManifestStatus.Invalid, null, $"it couldn't be read: {exception.Message}");
        }
    }
}