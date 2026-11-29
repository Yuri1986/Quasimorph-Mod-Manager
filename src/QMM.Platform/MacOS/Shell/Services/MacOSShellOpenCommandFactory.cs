using QMM.Core.Processes.Models;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Models;

namespace QMM.Platform.MacOS.Shell.Services;

/// <summary>
/// <see cref="IShellOpenCommandFactory" /> for MacOS: <c>open</c>, which opens folders in Finder and URLs in the default browser.
/// </summary>
public sealed class MacOSShellOpenCommandFactory : IShellOpenCommandFactory
{
    /// <inheritdoc />
    public ShellOpenCommand Create(string target)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);
        return new ShellOpenCommand(new ProcessRequest("open", [target]), ExitCodeIsReliable: true);
    }
}