using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.Installation.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Exceptions;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModScanner" /> on <see cref="IFileSystem" />: reads each folder's manifest and thumbnail, and detects
/// its source from QMM state and the folder name. A <c>state.json</c> written by a newer QMM is left untouched and
/// read as empty, so sources are detected from folder names alone.
/// </summary>
public sealed class ModScanner : IModScanner
{
    private const string ThumbnailFileName = "thumbnail.png";

    private static readonly string[] LeftoverSuffixes = [SwapSuffixes.Copy, SwapSuffixes.OldVersion];

    private readonly IFileSystem _fileSystem;
    private readonly IModManifestReader _manifestReader;
    private readonly ICaseInsensitiveFileFinder _fileFinder;
    private readonly IModSourceDetector _sourceDetector;
    private readonly IModStateStore _stateStore;
    private readonly ILogger<ModScanner> _logger;

    public ModScanner(
        IFileSystem fileSystem,
        IModManifestReader manifestReader,
        ICaseInsensitiveFileFinder fileFinder,
        IModSourceDetector sourceDetector,
        IModStateStore stateStore,
        ILogger<ModScanner> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(manifestReader);
        ArgumentNullException.ThrowIfNull(fileFinder);
        ArgumentNullException.ThrowIfNull(sourceDetector);
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(logger);

        _fileSystem = fileSystem;
        _manifestReader = manifestReader;
        _fileFinder = fileFinder;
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

            ManifestReadResult manifest;
            string? thumbnail;
            try
            {
                manifest = await ReadManifestAsync(folderPath, cancellationToken).ConfigureAwait(false);
                thumbnail = _fileFinder.Find(folderPath, ThumbnailFileName);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // One folder that can't be listed, or that was deleted during the scan, never fails the whole scan.
                if (!_fileSystem.Directory.Exists(folderPath))
                {
                    if (_logger.IsEnabled(LogLevel.Debug))
                    {
                        _logger.LogDebug("Mod folder {ModFolder} disappeared during the scan; skipped", folderPath);
                    }

                    continue;
                }

                _logger.LogWarning(exception, "Couldn't read the mod folder {ModFolder}", folderPath);
                manifest = new ManifestReadResult(ManifestStatus.Invalid, null, $"modmanifest.json couldn't be read: {exception.Message}");
                thumbnail = null;
            }

            var entry = state.GetValueOrDefault(folder);
            mods.Add(new InstalledMod(
                folder,
                folderPath,
                manifest,
                _sourceDetector.Detect(folder, entry),
                entry,
                thumbnail));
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
        var file = await _manifestReader.ReadAsync(folderPath, cancellationToken).ConfigureAwait(false);
        if (file.ReadError is { } exception)
        {
            _logger.LogWarning(exception, "Couldn't read {ManifestPath}", file.Path);
            return new ManifestReadResult(ManifestStatus.Invalid, null, $"modmanifest.json couldn't be read: {exception.Message}");
        }

        return file.Manifest ?? ManifestReadResult.Missing;
    }
}