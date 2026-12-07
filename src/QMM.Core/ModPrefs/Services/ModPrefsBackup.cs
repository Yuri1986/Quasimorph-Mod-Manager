using System.Globalization;
using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.ModPrefs.Abstractions;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.ModPrefs.Services;

/// <summary>
/// <see cref="IModPrefsBackup" /> on <see cref="IFileSystem" />, keeping <see cref="BackupsKept" /> backups. Backup
/// names sort by time, so the newest are the last in ordinal order.
/// </summary>
public sealed class ModPrefsBackup : IModPrefsBackup
{
    /// <summary>
    /// How many backups are kept.
    /// </summary>
    public const int BackupsKept = 10;

    private const string BackupPrefix = ModPrefsStore.FileName + ".qmm-";
    private const string BackupSuffix = ".bak";

    private readonly IFileSystem _fileSystem;
    private readonly IClock _clock;
    private readonly IFreePathFinder _freePathFinder;
    private readonly ILogger<ModPrefsBackup> _logger;

    public ModPrefsBackup(
        IFileSystem fileSystem,
        IClock clock,
        IFreePathFinder freePathFinder,
        ILogger<ModPrefsBackup> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(freePathFinder);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _clock = clock;
        _freePathFinder = freePathFinder;
        _logger = logger;
    }

    /// <inheritdoc />
    public void Create(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var folder = _fileSystem.Path.GetDirectoryName(path)!;
        var stamp = _clock.UtcNow.UtcDateTime.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var backupPath = _freePathFinder.Find(attempt => _fileSystem.Path.Combine(
            folder,
            attempt == 0
                ? $"{BackupPrefix}{stamp}{BackupSuffix}"
                : string.Create(CultureInfo.InvariantCulture, $"{BackupPrefix}{stamp}_{attempt}{BackupSuffix}")));

        _fileSystem.File.Copy(path, backupPath);
        PruneBackups(folder);
    }

    // The new backup exists, so stale ones that can't be listed or deleted (locked) never stop the write.
    private void PruneBackups(string folder)
    {
        List<string> stale;
        try
        {
            stale = [.. _fileSystem.Directory.EnumerateFiles(folder, $"{BackupPrefix}*{BackupSuffix}")
                .Where(file => _fileSystem.Path.GetFileName(file).StartsWith(BackupPrefix, StringComparison.Ordinal))
                .Order(StringComparer.Ordinal)
                .SkipLast(BackupsKept)];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't list the backups of modprefs.json in {GameDataFolder}", folder);
            return;
        }

        foreach (var file in stale)
        {
            try
            {
                _fileSystem.File.Delete(file);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(exception, "Couldn't remove the old backup {BackupPath}", file);
            }
        }
    }
}