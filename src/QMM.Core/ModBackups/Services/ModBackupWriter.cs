using System.IO.Abstractions;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.Extensions.Logging;

using QMM.Core.Archives.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Abstractions;
using QMM.Core.ModBackups.Exceptions;
using QMM.Core.ModBackups.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.ModBackups.Services;

/// <summary>
/// <see cref="IModBackupWriter" /> with <see cref="ZipArchive" /> through <see cref="IFileSystem" />. The zip goes
/// through <see cref="IAtomicFileWriter" />, so a failed or cancelled backup never leaves a half-written file in place
/// of an older one.
/// </summary>
public sealed class ModBackupWriter : IModBackupWriter
{
    private const string TemporarySuffix = ".qmm-tmp-";

    // The zip format stores dates from 1980 to 2107; a file time outside that keeps the entry's default.
    private static readonly DateTimeOffset EarliestZipTime = new(1980, 1, 2, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LatestZipTime = new(2107, 12, 30, 0, 0, 0, TimeSpan.Zero);

    private readonly IFileSystem _fileSystem;
    private readonly IAtomicFileWriter _writer;
    private readonly IPathContainment _containment;
    private readonly IClock _clock;
    private readonly IArchiveEntryPathResolver _entryNames;
    private readonly ILogger<ModBackupWriter> _logger;

    public ModBackupWriter(
        IFileSystem fileSystem,
        IAtomicFileWriter writer,
        IPathContainment containment,
        IClock clock,
        IArchiveEntryPathResolver entryNames,
        ILogger<ModBackupWriter> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(containment);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(entryNames);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _writer = writer;
        _containment = containment;
        _clock = clock;
        _entryNames = entryNames;
        _logger = logger;
    }

    /// <summary>
    /// The options <c>qmm-backup.json</c> is written and read with.
    /// </summary>
    internal static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <inheritdoc />
    public async Task WriteAsync(InstalledMod mod, string path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mod);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (mod.UniqueModName is not { } uniqueModName)
        {
            throw new ModBackupException($"{mod.Folder} has no valid modmanifest.json, so it can't be backed up.");
        }

        EnsureRestorable(mod.Folder, mod.Folder);
        var fullPath = _fileSystem.Path.GetFullPath(path);
        if (_containment.IsInside(mod.FolderPath, fullPath))
        {
            throw new ModBackupException($"A backup of {mod.Folder} can't be saved inside the mod's own folder.");
        }

        var metadata = new ModBackupFile(
            ModBackupFile.FormatName,
            ModBackupFile.CurrentVersion,
            _clock.UtcNow,
            new ModBackupEntry(mod.Folder, mod.DisplayTitle(), uniqueModName, mod.Source, mod.State?.TimeUpdated, mod.State?.InstalledAt));
        var bytes = JsonSerializer.SerializeToUtf8Bytes(metadata, Options);

        try
        {
            // Zipping is synchronous, so it runs on the thread pool, off the caller's (UI) thread.
            await Task.Run(
                    () => _writer.WriteAsync(
                        fullPath,
                        TemporarySuffix,
                        (stream, token) =>
                        {
                            WriteZip(stream, mod, bytes, token);
                            return Task.CompletedTask;
                        },
                        cancellationToken),
                    cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ModBackupException($"{mod.Folder} couldn't be backed up: {exception.Message}", exception);
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Backed up {ModFolder} to {BackupPath}", mod.Folder, fullPath);
        }
    }

    private void WriteZip(Stream stream, InstalledMod mod, byte[] metadata, CancellationToken cancellationToken)
    {
        if (!_fileSystem.Directory.Exists(mod.FolderPath))
        {
            throw new DirectoryNotFoundException($"{mod.FolderPath} doesn't exist.");
        }

        using var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
        var entry = zip.CreateEntry(ModBackupFile.FileName, CompressionLevel.Optimal);
        using (var output = entry.Open())
        {
            output.Write(metadata);
        }

        AddFolder(zip, mod.FolderPath, mod.Folder, cancellationToken);
    }

    private void AddFolder(ZipArchive zip, string folder, string entryPath, CancellationToken cancellationToken)
    {
        var files = _fileSystem.Directory.EnumerateFiles(folder).Order(StringComparer.Ordinal).ToList();
        var folders = _fileSystem.Directory.EnumerateDirectories(folder).Order(StringComparer.Ordinal).ToList();
        if (files.Count == 0 && folders.Count == 0)
        {
            zip.CreateEntry(entryPath + "/");
            return;
        }

        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var info = _fileSystem.FileInfo.New(file);
            if (IsLink(info))
            {
                continue;
            }

            EnsureRestorable(info.Name, file);
            var entry = zip.CreateEntry(entryPath + "/" + info.Name, CompressionLevel.Optimal);
            var lastWrite = new DateTimeOffset(info.LastWriteTimeUtc, TimeSpan.Zero);
            if (lastWrite >= EarliestZipTime && lastWrite <= LatestZipTime)
            {
                entry.LastWriteTime = lastWrite;
            }

            using var input = _fileSystem.File.OpenRead(file);
            using var output = entry.Open();
            input.CopyTo(output);
        }

        foreach (var subfolder in folders)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var info = _fileSystem.DirectoryInfo.New(subfolder);
            if (!IsLink(info))
            {
                EnsureRestorable(info.Name, subfolder);
                AddFolder(zip, subfolder, entryPath + "/" + info.Name, cancellationToken);
            }
        }
    }

    // A zip made on Linux must open on Windows: a name that the extractor refuses or splits fails the backup now, rather
    // than the restore later.
    private void EnsureRestorable(string name, string path)
    {
        if (!_entryNames.IsExtractedAsItself(name))
        {
            throw new ModBackupException(
                $"{path} can't be backed up: QMM can't restore a name with ':' or '\\' in it. Rename it, then try again.");
        }
    }

    private bool IsLink(IFileSystemInfo entry)
    {
        if (entry.LinkTarget is null)
        {
            return false;
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Skipped the link {LinkPath} while backing up a mod", entry.FullName);
        }

        return true;
    }
}