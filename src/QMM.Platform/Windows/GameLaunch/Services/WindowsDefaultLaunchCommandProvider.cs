using System.IO.Abstractions;

using QMM.Core.GameLaunch.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.Windows.GameLaunch.Services;

/// <summary>
/// Runs <c>Quasimorph.exe</c> from the game folder.
/// </summary>
public sealed class WindowsDefaultLaunchCommandProvider(IFileSystem fileSystem) : IDefaultLaunchCommandProvider
{
    /// <inheritdoc />
    public ProcessRequest? Create(string gameFolder)
    {
        var executable = fileSystem.Path.Combine(gameFolder, "Quasimorph.exe");
        return fileSystem.File.Exists(executable) ? new ProcessRequest(executable, [], gameFolder) : null;
    }
}