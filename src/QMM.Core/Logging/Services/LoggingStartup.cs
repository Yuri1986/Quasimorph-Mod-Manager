using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.Core.Logging.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;

namespace QMM.Core.Logging.Services;

/// <summary>
/// <see cref="ILoggingStartup" />: first entries, then cleanup of the folder this run logs to.
/// </summary>
public sealed class LoggingStartup : ILoggingStartup
{
    private readonly IStartupLogWriter _writer;
    private readonly ILogRetentionCleaner _cleaner;
    private readonly ILogSession _session;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly ILogger<LoggingStartup> _logger;

    public LoggingStartup(
        IStartupLogWriter writer,
        ILogRetentionCleaner cleaner,
        ILogSession session,
        IOptionsMonitor<QmmSettings> settings,
        ILogger<LoggingStartup> logger)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(cleaner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(logger);
        _writer = writer;
        _cleaner = cleaner;
        _session = session;
        _settings = settings;
        _logger = logger;
    }

    /// <inheritdoc />
    public void Run()
    {
        try
        {
            _writer.Write();
            if (_session.Target.Folder is { } folder)
            {
                Clean(folder);
            }
        }
#pragma warning disable CA1031 // Logging must never stop QMM from starting (spec "Logging", Fallback).
        catch (Exception exception)
#pragma warning restore CA1031
        {
            _logger.LogError(exception, "Logging startup failed");
        }
    }

    // An invalid retention (only possible by editing settings.json) could put the cutoff at or after now and delete
    // every earlier log file, so it deletes nothing.
    private void Clean(string folder)
    {
        var retentionDays = _settings.CurrentValue.LogRetentionDays;
        if (retentionDays is < LogRetentionDaysValidator.Minimum or > LogRetentionDaysValidator.Maximum)
        {
            _logger.LogWarning(
                "Kept old log files: the log retention of {RetentionDays} days isn't between {Minimum} and {Maximum}",
                retentionDays,
                LogRetentionDaysValidator.Minimum,
                LogRetentionDaysValidator.Maximum);
            return;
        }

        _cleaner.Clean(folder, _session.StartedAt, retentionDays);
    }
}