using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.Installation.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Storage.Exceptions;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModScanner" /> on <see cref="IFileSystem" />: reads each folder's manifest and thumbnail, and detects
/// its source from QMM state and the folder name. A <c>state.json</c> written by a newer QMM is left untouched and
/// read as empty, so sources are detected from folder names alone.
/// </summary>
public sealed class ModScanner : IModScanner
{
    private const string ManifestFileName = "modmanifest.json";
    private const string ThumbnailFileName = "thumbnail.png";

    private static readonly string[] LeftoverSuffixes = [SwapSuffixes.Copy, SwapSuffixes.OldVersion];

    private readonly IFileSystem _fileSystem;
    private readonly IModManifestParser _parser;
    private readonly IModSourceDetector _sourceDetector;
    private readonly IModStateStore _stateStore;
    private readonly ILogger<ModScanner> _logger;

    public ModScanner(
        IFileSystem fileSystem,
        IModManifestParser parser,
        IModSourceDetector sourceDetector,
        IModStateStore stateStore,
        ILogger<ModScanner> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(sourceDetector);
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(logger);

        _fileSystem = fileSystem;
        _parser = parser;
        _sourceDetector = sourceDetector;
        _stateStore = stateStore;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<InstalledMod>> ScanAsync(string modsFolder, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modsFolder);

        if (!_fileSystem.Directory.Exists(modsFolder))
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Mods folder {ModsFolder} doesn't exist; nothing to scan", modsFolder);
            }

            return [];
        }

        var state = await LoadStateAsync(cancellationToken).ConfigureAwait(false);
        var mods = new List<InstalledMod>();
        foreach (var folderPath in _fileSystem.Directory.EnumerateDirectories(modsFolder))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var folder = _fileSystem.Path.GetFileName(folderPath);
            if (LeftoverSuffixes.Any(suffix => folder.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var entry = state.GetValueOrDefault(folder);
            mods.Add(new InstalledMod(
                folder,
                folderPath,
                await ReadManifestAsync(folderPath, cancellationToken).ConfigureAwait(false),
                _sourceDetector.Detect(folder, entry),
                entry,
                FindFile(folderPath, ThumbnailFileName)));
        }

        mods.Sort((left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.Folder, right.Folder));
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Scanned {ModCount} mod folders in {ModsFolder}", mods.Count, modsFolder);
        }

        return mods;
    }

    private async Task<IReadOnlyDictionary<string, ModStateEntry>> LoadStateAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _stateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (JsonFileVersionTooNewException exception)
        {
            _logger.LogWarning(
                exception,
                "state.json was written by a newer QMM; mods are detected from their folder names");
            return new Dictionary<string, ModStateEntry>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private async Task<ManifestReadResult> ReadManifestAsync(string folderPath, CancellationToken cancellationToken)
    {
        var path = FindFile(folderPath, ManifestFileName);
        if (path is null)
        {
            return ManifestReadResult.Missing;
        }

        string json;
        try
        {
            json = await _fileSystem.File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't read {ManifestPath}", path);
            return new ManifestReadResult(ManifestStatus.Invalid, null, $"modmanifest.json couldn't be read: {exception.Message}");
        }

        return _parser.Parse(json);
    }

    /// <summary>
    /// Finds <paramref name="fileName" /> in <paramref name="folderPath" />, matching the name case-insensitively
    /// (mods made on Windows may ship <c>ModManifest.json</c>, which a Linux file system tells apart).
    /// </summary>
    private string? FindFile(string folderPath, string fileName)
    {
        var exact = _fileSystem.Path.Combine(folderPath, fileName);
        return _fileSystem.File.Exists(exact)
            ? exact
            : _fileSystem.Directory.EnumerateFiles(folderPath)
                .FirstOrDefault(file => string.Equals(
                    _fileSystem.Path.GetFileName(file),
                    fileName,
                    StringComparison.OrdinalIgnoreCase));
    }
}