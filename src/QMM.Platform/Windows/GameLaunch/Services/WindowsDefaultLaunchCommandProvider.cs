using System.IO.Abstractions;

using QMM.Core.GameLaunch.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.Windows.GameLaunch.Services;

/// <summary>
/// Runs <c>Quasimorph.exe</c> from the game folder.
/// </summary>
public sealed class WindowsDefaultLaunchCommandProvider : IDefaultLaunchCommandProvider
{
    private readonly IFileSystem _fileSystem;

    public WindowsDefaultLaunchCommandProvider(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public ProcessRequest? Create(string gameFolder)
    {
        var executable = _fileSystem.Path.Combine(gameFolder, "Quasimorph.exe");
        return _fileSystem.File.Exists(executable) ? new ProcessRequest(executable, [], gameFolder) : null;
    }
}