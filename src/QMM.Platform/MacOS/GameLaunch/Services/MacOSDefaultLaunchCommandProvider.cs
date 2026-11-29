using System.IO.Abstractions;

using QMM.Core.GameLaunch.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.MacOS.GameLaunch.Services;

/// <summary>
/// Opens <c>Quasimorph.app</c> from the game folder with <c>open</c>. A Windows build needs CrossOver or Wine, so it
/// needs the Launch command setting.
/// </summary>
public sealed class MacOSDefaultLaunchCommandProvider(IFileSystem fileSystem) : IDefaultLaunchCommandProvider
{
    /// <inheritdoc />
    public ProcessRequest? Create(string gameFolder)
    {
        var bundle = fileSystem.Path.Combine(gameFolder, "Quasimorph.app");
        return fileSystem.Directory.Exists(bundle) ? new ProcessRequest("open", [bundle], gameFolder) : null;
    }
}