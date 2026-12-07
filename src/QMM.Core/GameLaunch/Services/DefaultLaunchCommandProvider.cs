using System.IO.Abstractions;

using QMM.Core.GameLaunch.Abstractions;
using QMM.Core.GameLaunch.Models;
using QMM.Core.Processes.Models;

namespace QMM.Core.GameLaunch.Services;

/// <summary>
/// Runs the OS's <see cref="GameExecutable" /> from the game folder if the folder has it. On Linux a Windows build
/// needs Wine or a launcher, so it needs the Launch command setting.
/// </summary>
public sealed class DefaultLaunchCommandProvider : IDefaultLaunchCommandProvider
{
    private readonly IFileSystem _fileSystem;
    private readonly GameExecutable _executable;

    public DefaultLaunchCommandProvider(IFileSystem fileSystem, GameExecutable executable)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(executable);
        _fileSystem = fileSystem;
        _executable = executable;
    }

    /// <inheritdoc />
    public ProcessRequest? Create(string gameFolder)
    {
        var executable = _fileSystem.Path.Combine(gameFolder, _executable.FileName);
        return _fileSystem.File.Exists(executable) ? new ProcessRequest(executable, [], gameFolder) : null;
    }
}