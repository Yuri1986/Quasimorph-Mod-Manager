using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.GameDetection.Abstractions;
using QMM.Core.GameDetection.Models;
using QMM.Core.Host.Abstractions;
using QMM.Platform.Shared.GameDetection.Models;
using QMM.Platform.Shared.GameDetection.Services;

namespace QMM.Platform.Linux.GameDetection.Services;

/// <summary>
/// Finds the game on Linux: Heroic's GOG library (native and Flatpak), then <c>~/Games/Heroic/Quasimorph</c> and
/// <c>~/GOG Games/Quasimorph</c>. Lutris and Bottles are set up manually (spec).
/// </summary>
public sealed class LinuxGameLocator(
    IFileSystem fileSystem,
    IHeroicGogLibrary heroic,
    ISystemEnvironment environment,
    ILogger<LinuxGameLocator> logger) : FolderLocatorBase(fileSystem, logger), IGameLocator
{
    /// <inheritdoc />
    public Task<IReadOnlyList<DetectedFolder>> FindAsync(CancellationToken cancellationToken = default) =>
        CollectAsync(
            [
                new CandidateSource("Heroic GOG library", FromHeroicAsync),
                Source("common folders", FromCommonFolders),
            ],
            cancellationToken);

    private async Task<IEnumerable<DetectedFolder>> FromHeroicAsync(CancellationToken cancellationToken) =>
        (await heroic.GetInstallPathsAsync(cancellationToken).ConfigureAwait(false))
        .Select(path => new DetectedFolder(path, DetectionSource.HeroicLibrary));

    private IEnumerable<DetectedFolder> FromCommonFolders()
    {
        var home = environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return string.IsNullOrEmpty(home)
            ? []
            :
            [
                new DetectedFolder(
                    FileSystem.Path.Combine(home, "Games", "Heroic", QuasimorphGame.Name),
                    DetectionSource.CommonFolder),
                new DetectedFolder(
                    FileSystem.Path.Combine(home, "GOG Games", QuasimorphGame.Name),
                    DetectionSource.CommonFolder),
            ];
    }
}