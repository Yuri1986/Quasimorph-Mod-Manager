using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.GameDetection.Abstractions;
using QMM.Core.GameDetection.Models;
using QMM.Core.Host.Abstractions;
using QMM.Platform.Shared.GameDetection.Services;

namespace QMM.Platform.MacOS.GameDetection.Services;

/// <summary>
/// Finds a native macOS build: <c>/Applications/Quasimorph.app</c>, then <c>~/Applications/Quasimorph.app</c>.
/// Whether a native build exists is unverified (spec); without one this finds nothing and the user sets the folder
/// manually (for example a Windows build under CrossOver or Wine).
/// </summary>
public sealed class MacOSGameLocator(
    IFileSystem fileSystem,
    ISystemEnvironment environment,
    ILogger<MacOSGameLocator> logger) : FolderLocatorBase(fileSystem, logger), IGameLocator
{
    private const string Bundle = QuasimorphGame.Name + ".app";

    /// <inheritdoc />
    public Task<IReadOnlyList<DetectedFolder>> FindAsync(CancellationToken cancellationToken = default) =>
        CollectAsync([Source("application folders", FromApplicationFolders)], cancellationToken);

    private IEnumerable<DetectedFolder> FromApplicationFolders()
    {
        // The system folder is /Applications: the root of the volume that holds the home folder ("/" on macOS).
        var home = environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var root = string.IsNullOrEmpty(home)
            ? FileSystem.Path.DirectorySeparatorChar.ToString()
            : FileSystem.Path.GetPathRoot(home);
        if (!string.IsNullOrEmpty(root))
        {
            yield return new DetectedFolder(
                FileSystem.Path.Combine(root, "Applications", Bundle),
                DetectionSource.ApplicationsFolder);
        }

        if (!string.IsNullOrEmpty(home))
        {
            yield return new DetectedFolder(
                FileSystem.Path.Combine(home, "Applications", Bundle),
                DetectionSource.ApplicationsFolder);
        }
    }
}