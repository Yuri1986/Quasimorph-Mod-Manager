using Microsoft.Extensions.Logging;

using QMM.App.Shell.Abstractions;
using QMM.Core.Shell.Abstractions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="ILogFileOpener" /> through <see cref="IShellLauncher.OpenLogFileAsync" />, which also refuses a file that
/// isn't a log; a failure (see <see cref="ShellOpenerBase" />) is returned to the caller.
/// </summary>
public sealed class LogFileOpener : ShellOpenerBase, ILogFileOpener
{
    private readonly IShellLauncher _shell;

    public LogFileOpener(IShellLauncher shell, ILogger<LogFileOpener> logger)
        : base(logger)
    {
        ArgumentNullException.ThrowIfNull(shell);
        _shell = shell;
    }

    /// <inheritdoc />
    public Task<string?> TryOpenAsync(string path) =>
        TryOpenAsync(() => _shell.OpenLogFileAsync(path, CancellationToken.None), path);
}