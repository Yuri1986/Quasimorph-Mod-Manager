using QMM.Core.Processes.Models;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Models;

namespace QMM.Platform.Windows.Shell.Services;

/// <summary>
/// <see cref="IShellOpenCommandFactory" /> for Windows: <c>explorer</c>, which opens folders in File Explorer and URLs in the default browser. It returns exit code 1 even
/// after opening a window, so its exit code is ignored.
/// </summary>
public sealed class WindowsShellOpenCommandFactory : IShellOpenCommandFactory
{
    /// <inheritdoc />
    public ShellOpenCommand Create(string target)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);
        return new ShellOpenCommand(new ProcessRequest("explorer", [target]), ExitCodeIsReliable: false);
    }
}