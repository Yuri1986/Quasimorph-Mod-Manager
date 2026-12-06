using Microsoft.Extensions.Logging;

using QMM.App.Shell.Abstractions;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Exceptions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="ILogFileOpener" /> through <see cref="IShellLauncher.OpenLogFileAsync" />, which refuses a file that
/// isn't a log (<see cref="ArgumentException" />), reports a missing file or an unusable path
/// (<see cref="IOException" />) and an opener that can't be started (<see cref="ShellLaunchException" />).
/// </summary>
public sealed class LogFileOpener : ILogFileOpener
{
    private readonly IShellLauncher _shell;
    private readonly ILogger<LogFileOpener> _logger;

    public LogFileOpener(IShellLauncher shell, ILogger<LogFileOpener> logger)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(logger);
        _shell = shell;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<string?> TryOpenAsync(string path)
    {
        try
        {
            await _shell.OpenLogFileAsync(path, CancellationToken.None);
            return null;
        }
        catch (Exception exception) when (exception is ShellLaunchException or IOException or ArgumentException)
        {
            _logger.LogWarning(exception, "Couldn't open {LogFile}", path);
            return exception.Message;
        }
    }
}