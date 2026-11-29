using QMM.Core.Processes.Models;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Models;

namespace QMM.Platform.Linux.Shell.Services;

/// <summary>
/// <see cref="IShellOpenCommandFactory" /> for Linux: <c>xdg-open</c>, which uses the desktop's file manager and default browser.
/// </summary>
public sealed class LinuxShellOpenCommandFactory : IShellOpenCommandFactory
{
    /// <inheritdoc />
    public ShellOpenCommand Create(string target)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);
        return new ShellOpenCommand(new ProcessRequest("xdg-open", [target]), ExitCodeIsReliable: true);
    }
}