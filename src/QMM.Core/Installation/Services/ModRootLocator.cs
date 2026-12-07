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
    private const string ManifestFileName = "modmanifest.json";

    private readonly IFileSystem _fileSystem;
    private readonly IModManifestParser _parser;

    public ModRootLocator(IFileSystem fileSystem, IModManifestParser parser)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(parser);
        _fileSystem = fileSystem;
        _parser = parser;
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
        var manifestPath = FindManifest(root);
        if (manifestPath is null)
        {
            var subfolders = _fileSystem.Directory.EnumerateDirectories(sourceFolder).ToList();
            if (subfolders.Count == 1 && FindManifest(subfolders[0]) is { } wrapped)
            {
                root = subfolders[0];
                manifestPath = wrapped;
            }
            else
            {
                throw new ModInstallException($"{sourceFolder} has no modmanifest.json, so it isn't a Quasimorph mod.");
            }
        }

        string json;
        try
        {
            json = await _fileSystem.File.ReadAllTextAsync(manifestPath, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ModInstallException($"{manifestPath} couldn't be read: {exception.Message}", exception);
        }

        var result = _parser.Parse(json);
        return result is { Status: ManifestStatus.Valid, Manifest: { } manifest }
            ? new ModRoot(root, manifest)
            : throw new ModInstallException($"{manifestPath} can't be used: {result.Error}");
    }

    private string? FindManifest(string folder)
    {
        var exact = _fileSystem.Path.Combine(folder, ManifestFileName);
        return _fileSystem.File.Exists(exact)
            ? exact
            : _fileSystem.Directory.EnumerateFiles(folder)
                .FirstOrDefault(file => string.Equals(
                    _fileSystem.Path.GetFileName(file),
                    ManifestFileName,
                    StringComparison.OrdinalIgnoreCase));
    }
}