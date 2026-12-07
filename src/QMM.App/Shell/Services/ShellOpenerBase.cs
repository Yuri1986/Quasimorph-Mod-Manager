using Microsoft.Extensions.Logging;

using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Exceptions;

namespace QMM.App.Shell.Services;

/// <summary>
/// The base of the openers that go through <see cref="IShellLauncher" /> (<c>FolderOpener</c>,
/// <c>LogFileOpener</c>, <c>PageOpener</c>): one attempt, whose failure is logged once as a warning and returned as
/// its reason. The launcher refuses an unusable target (<see cref="ArgumentException" />), reports a missing file or
/// folder (<see cref="IOException" />) and a program that can't be started (<see cref="ShellLaunchException" />).
/// </summary>
public abstract class ShellOpenerBase
{
    private readonly ILogger _logger;

    /// <param name="logger">The derived opener's own <c>ILogger&lt;T&gt;</c>.</param>
    protected ShellOpenerBase(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <summary>
    /// Runs <paramref name="open" />; <paramref name="target" /> names what it opens in the log.
    /// </summary>
    /// <returns><see langword="null" /> when it opened, otherwise why it didn't.</returns>
    protected async Task<string?> TryOpenAsync(Func<Task> open, object target)
    {
        ArgumentNullException.ThrowIfNull(open);
        try
        {
            await open();
            return null;
        }
        catch (Exception exception) when (exception is ShellLaunchException or IOException or ArgumentException)
        {
            _logger.LogWarning(exception, "Couldn't open {Target}", target);
            return exception.Message;
        }
    }
}