using System.IO.Abstractions;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Storage.Abstractions;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModManifestReader" /> on <see cref="IFileSystem" />, <see cref="ICaseInsensitiveFileFinder" /> and
/// <see cref="IModManifestParser" />.
/// </summary>
public sealed class ModManifestReader : IModManifestReader
{
    /// <summary>
    /// The manifest's file name (matched case-insensitively).
    /// </summary>
    public const string FileName = "modmanifest.json";

    private readonly IFileSystem _fileSystem;
    private readonly ICaseInsensitiveFileFinder _fileFinder;
    private readonly IModManifestParser _parser;

    public ModManifestReader(IFileSystem fileSystem, ICaseInsensitiveFileFinder fileFinder, IModManifestParser parser)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(fileFinder);
        ArgumentNullException.ThrowIfNull(parser);
        _fileSystem = fileSystem;
        _fileFinder = fileFinder;
        _parser = parser;
    }

    /// <inheritdoc />
    public string? Find(string folder) => _fileFinder.Find(folder, FileName);

    /// <inheritdoc />
    public async Task<ManifestFileReadResult> ReadAsync(string folder, CancellationToken cancellationToken = default)
    {
        if (Find(folder) is not { } path)
        {
            return ManifestFileReadResult.NotFound;
        }

        string json;
        try
        {
            json = await _fileSystem.File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new ManifestFileReadResult(path, null, exception);
        }

        return new ManifestFileReadResult(path, _parser.Parse(json), null);
    }
}