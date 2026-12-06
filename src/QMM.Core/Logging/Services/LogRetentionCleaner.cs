using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.Logging.Abstractions;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.Logging.Services;

/// <summary>
/// <see cref="ILogRetentionCleaner" /> that judges age by each file's last write time.
/// </summary>
public sealed class LogRetentionCleaner : ILogRetentionCleaner
{
    private readonly IFileSystem _fileSystem;
    private readonly IClock _clock;
    private readonly ILogFileNaming _naming;
    private readonly ILogger<LogRetentionCleaner> _logger;

    public LogRetentionCleaner(
        IFileSystem fileSystem,
        IClock clock,
        ILogFileNaming naming,
        ILogger<LogRetentionCleaner> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(naming);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _clock = clock;
        _naming = naming;
        _logger = logger;
    }

    /// <inheritdoc />
    public int Clean(string folder, DateTimeOffset runStart, int retentionDays)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        var cutoff = _clock.UtcNow.UtcDateTime - TimeSpan.FromDays(retentionDays);
        string[] files;
        try
        {
            files = _fileSystem.Directory.GetFiles(folder, _naming.SearchPattern);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't list old log files in {LogFolder}", folder);
            return 0;
        }

        var deleted = 0;
        foreach (var file in files)
        {
            var name = _fileSystem.Path.GetFileName(file);
            if (!_naming.IsLogFile(name) || _naming.BelongsToRun(name, runStart))
            {
                continue;
            }

            try
            {
                if (_fileSystem.File.GetLastWriteTimeUtc(file) < cutoff)
                {
                    _fileSystem.File.Delete(file);
                    deleted++;
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(exception, "Couldn't delete old log file {LogFile}", file);
            }
        }

        if (deleted > 0 && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Deleted {Count} log files older than {RetentionDays} days",
                deleted,
                retentionDays);
        }

        return deleted;
    }
}