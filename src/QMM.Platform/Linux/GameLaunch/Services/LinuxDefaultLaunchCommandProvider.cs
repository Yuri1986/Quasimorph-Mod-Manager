using System.IO.Abstractions;

using QMM.Core.GameLaunch.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.Linux.GameLaunch.Services;

/// <summary>
/// Runs a native Linux build (<c>Quasimorph.x86_64</c>) if the game folder has one. A Windows build needs Wine or a
/// launcher, so it needs the Launch command setting.
/// </summary>
public sealed class LinuxDefaultLaunchCommandProvider(IFileSystem fileSystem) : IDefaultLaunchCommandProvider
{
    /// <inheritdoc />
    public ProcessRequest? Create(string gameFolder)
    {
        var executable = fileSystem.Path.Combine(gameFolder, "Quasimorph.x86_64");
        return fileSystem.File.Exists(executable) ? new ProcessRequest(executable, [], gameFolder) : null;
    }
}