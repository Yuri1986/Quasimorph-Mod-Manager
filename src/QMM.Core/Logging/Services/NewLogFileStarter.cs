using Microsoft.Extensions.Logging;

using QMM.Core.Logging.Abstractions;

namespace QMM.Core.Logging.Services;

/// <summary>
/// <see cref="INewLogFileStarter" />: notes the switch in the old file, switches, then writes the first entries (version,
/// OS, settings) into the new one, so every file can be read on its own.
/// </summary>
public sealed class NewLogFileStarter : INewLogFileStarter
{
    private readonly ILogFileSwitcher _switcher;
    private readonly IStartupLogWriter _writer;
    private readonly ILogger<NewLogFileStarter> _logger;

    public NewLogFileStarter(ILogFileSwitcher switcher, IStartupLogWriter writer, ILogger<NewLogFileStarter> logger)
    {
        ArgumentNullException.ThrowIfNull(switcher);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(logger);
        _switcher = switcher;
        _writer = writer;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task StartAsync() => Task.Run(Start);

    private void Start()
    {
        var previous = _switcher.CurrentFilePath;
        if (previous is null)
        {
            _logger.LogInformation("Cleared the log view; this run has no log file");
            return;
        }

        _logger.LogInformation("Cleared the log view; continuing in a new log file");
        string? current;
        try
        {
            current = _switcher.SwitchToNewFile();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't start a new log file; logging continues in {LogFile}", previous);
            return;
        }

        _writer.Write();
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Continued from {PreviousLogFile} into {LogFile}", previous, current);
        }
    }
}