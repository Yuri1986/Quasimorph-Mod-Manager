using System.IO.Abstractions;
using System.Text.Json;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;
using QMM.Core.ModBackups.Abstractions;
using QMM.Core.ModBackups.Models;

namespace QMM.Core.ModBackups.Services;

/// <summary>
/// <see cref="IModBackupReader" />: reads <c>qmm-backup.json</c> and lets the <see cref="IModSourceRestorer" /> of the
/// recorded source's kind restore it (Workshop and GitHub). A mod from an archive or found by hand has nothing QMM could
/// update, so it is imported like any archive.
/// </summary>
public sealed class ModBackupReader : IModBackupReader
{
    // The metadata is well under a kilobyte; anything far larger isn't QMM's.
    private const long MaxFileBytes = 1024 * 1024;

    private readonly IFileSystem _fileSystem;
    private readonly IReadOnlyList<IModSourceRestorer> _restorers;
    private readonly StringComparison _folderComparison;
    private readonly ILogger<ModBackupReader> _logger;

    public ModBackupReader(
        IFileSystem fileSystem,
        IEnumerable<IModSourceRestorer> restorers,
        IAppDataLocation location,
        ILogger<ModBackupReader> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(restorers);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _restorers = [.. restorers];
        _folderComparison = location.PathComparison;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<RestoredMod?> ReadAsync(
        string stagingFolder,
        IReadOnlyList<FoundModRoot> roots,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stagingFolder);
        ArgumentNullException.ThrowIfNull(roots);

        if (FindMetadata(stagingFolder) is not { } path)
        {
            return null;
        }

        var entry = await ReadEntryAsync(path, cancellationToken).ConfigureAwait(false);
        if (entry is null)
        {
            return null;
        }

        var root = roots
            .Where(root => string.Equals(root.UniqueModName, entry.UniqueModName, StringComparison.Ordinal))
            .OrderByDescending(root => string.Equals(_fileSystem.Path.GetFileName(root.Path), entry.Folder, _folderComparison))
            .FirstOrDefault();
        if (root is null)
        {
            _logger.LogWarning(
                "The backup metadata {MetadataPath} names {UniqueModName}, which the backup doesn't hold; it is imported as an archive",
                path,
                entry.UniqueModName);
            return null;
        }

        if (CreateSource(root, entry) is not { } source)
        {
            return null;
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Found the backup metadata of {ModFolder} in {MetadataPath}", entry.Folder, path);
        }

        return new RestoredMod(root, source);
    }

    private string? FindMetadata(string stagingFolder)
    {
        var directory = _fileSystem.Directory;
        var path = _fileSystem.Path.Combine(stagingFolder, ModBackupFile.FileName);
        if (_fileSystem.File.Exists(path))
        {
            return path;
        }

        // "Add folder" copies the picked folder into staging under its own name.
        if (directory.EnumerateFiles(stagingFolder).Any())
        {
            return null;
        }

        var folders = directory.EnumerateDirectories(stagingFolder).Take(2).ToList();
        if (folders.Count != 1)
        {
            return null;
        }

        path = _fileSystem.Path.Combine(folders[0], ModBackupFile.FileName);
        return _fileSystem.File.Exists(path) ? path : null;
    }

    private async Task<ModBackupEntry?> ReadEntryAsync(string path, CancellationToken cancellationToken)
    {
        ModBackupFile? file;
        try
        {
            if (_fileSystem.FileInfo.New(path).Length > MaxFileBytes)
            {
                return Ignore(path, "it is too large");
            }

            file = JsonSerializer.Deserialize<ModBackupFile>(
                await _fileSystem.File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false),
                ModBackupFile.SerializerOptions);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            return Ignore(path, $"it isn't valid: {exception.Message}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Ignore(path, $"it can't be read: {exception.Message}");
        }

        return file switch
        {
            null => Ignore(path, "it is empty"),
            { Format: not ModBackupFile.FormatName } => Ignore(path, "it is another format"),
            { Version: < 1 } => Ignore(path, "its version isn't valid"),
            { Version: > ModBackupFile.CurrentVersion } => Ignore(path, "a newer QMM wrote it"),
            { Mod: null } => Ignore(path, "it names no mod"),
            { Mod: { } mod } when string.IsNullOrWhiteSpace(mod.UniqueModName)
                || string.IsNullOrWhiteSpace(mod.Folder)
                || mod.Source is null => Ignore(path, "it is incomplete"),
            { Mod: { } mod } => mod,
        };
    }

    private IModSource? CreateSource(FoundModRoot root, ModBackupEntry entry)
    {
        if (_restorers.FirstOrDefault(restorer => restorer.Handles(entry)) is { } restorer)
        {
            return restorer.Restore(root, entry);
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("The backup of {ModFolder} has no source QMM can update; it is imported as an archive", entry.Folder);
        }

        return null;
    }

    private ModBackupEntry? Ignore(string path, string reason)
    {
        _logger.LogWarning(
            "Ignored the backup metadata {MetadataPath} because {Reason}; the backup is imported as an archive",
            path,
            reason);
        return null;
    }
}