using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.GameDetection.Abstractions;
using QMM.Core.GameDetection.Models;
using QMM.Core.Host.Abstractions;
using QMM.Platform.Shared.GameDetection.Services;

namespace QMM.Platform.MacOS.GameDetection.Services;

/// <summary>
/// Finds the game data folder of a native macOS build: Unity's default
/// <c>~/Library/Application Support/Magnum Scriptum LTD/Quasimorph</c> (unverified, like the native build itself).
/// </summary>
public sealed class MacOSGameDataLocator(
    IFileSystem fileSystem,
    ISystemEnvironment environment,
    ILogger<MacOSGameDataLocator> logger) : FolderLocatorBase(fileSystem, logger), IGameDataLocator
{
    /// <inheritdoc />
    public Task<IReadOnlyList<DetectedFolder>> FindAsync(CancellationToken cancellationToken = default) =>
        CollectAsync([Source("Unity native default", FromUnityDefault)], cancellationToken);

    private IEnumerable<DetectedFolder> FromUnityDefault()
    {
        var home = environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return string.IsNullOrEmpty(home)
            ? []
            :
            [
                new DetectedFolder(
                    FileSystem.Path.Combine(
                        home, "Library", "Application Support", QuasimorphGame.Company, QuasimorphGame.Name),
                    DetectionSource.UnityNativeDefault),
            ];
    }
}