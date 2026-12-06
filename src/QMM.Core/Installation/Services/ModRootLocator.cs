using System.IO.Abstractions;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Installation.Services;

/// <summary>
/// <see cref="IModRootLocator" /> on <see cref="IFileSystem" /> and the manifest parser.
/// </summary>
public sealed class ModRootLocator : IModRootLocator
{
    private readonly IFileSystem _fileSystem;
    private readonly IModManifestReader _manifestReader;

    public ModRootLocator(IFileSystem fileSystem, IModManifestReader manifestReader)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(manifestReader);
        _fileSystem = fileSystem;
        _manifestReader = manifestReader;
    }

    /// <inheritdoc />
    public async Task<ModRoot> LocateAsync(string sourceFolder, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceFolder);
        if (!_fileSystem.Directory.Exists(sourceFolder))
        {
            throw new ModInstallException($"The downloaded mod folder {sourceFolder} doesn't exist.");
        }

        var root = sourceFolder;
        if (_manifestReader.Find(root) is null)
        {
            var subfolders = _fileSystem.Directory.EnumerateDirectories(sourceFolder).ToList();
            root = subfolders.Count == 1 && _manifestReader.Find(subfolders[0]) is not null
                ? subfolders[0]
                : throw NoManifest(sourceFolder);
        }

        var file = await _manifestReader.ReadAsync(root, cancellationToken).ConfigureAwait(false);
        if (file.Path is not { } manifestPath)
        {
            throw NoManifest(sourceFolder);
        }

        if (file.ReadError is { } exception)
        {
            throw new ModInstallException($"{manifestPath} couldn't be read: {exception.Message}", exception);
        }

        var result = file.Manifest!;
        return result is { Status: ManifestStatus.Valid, Manifest: { } manifest }
            ? new ModRoot(root, manifest)
            : throw new ModInstallException($"{manifestPath} can't be used: {result.Error}");
    }

    private static ModInstallException NoManifest(string sourceFolder) =>
        new($"{sourceFolder} has no modmanifest.json, so it isn't a Quasimorph mod.");
}