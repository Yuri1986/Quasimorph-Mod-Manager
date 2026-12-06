using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.GameDetection.Abstractions;
using QMM.Core.GameDetection.Models;
using QMM.Core.Host.Abstractions;
using QMM.Platform.Shared.GameDetection.Models;
using QMM.Platform.Shared.GameDetection.Services;

namespace QMM.Platform.Linux.GameDetection.Services;

/// <summary>
/// Finds the game data folder on Linux: inside each Wine or Proton prefix Heroic names,
/// <c>drive_c/users/*/AppData/LocalLow/Magnum Scriptum LTD/Quasimorph</c> (Proton keeps the Wine prefix in
/// <c>pfx/</c>), then Unity's native default <c>$XDG_CONFIG_HOME/unity3d/Magnum Scriptum LTD/Quasimorph</c>.
/// </summary>
public sealed class LinuxGameDataLocator : FolderLocatorBase, IGameDataLocator
{
    private readonly IHeroicGogLibrary _heroic;
    private readonly ISystemEnvironment _environment;

    public LinuxGameDataLocator(
        IFileSystem fileSystem,
        IHeroicGogLibrary heroic,
        ISystemEnvironment environment,
        ILogger<LinuxGameDataLocator> logger)
        : base(fileSystem, logger)
    {
        ArgumentNullException.ThrowIfNull(heroic);
        ArgumentNullException.ThrowIfNull(environment);
        _heroic = heroic;
        _environment = environment;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DetectedFolder>> FindAsync(CancellationToken cancellationToken = default) =>
        CollectAsync(
            [
                new CandidateSource("Heroic Wine prefix", FromHeroicPrefixesAsync),
                Source("Unity native default", FromUnityDefault),
            ],
            cancellationToken);

    private async Task<IEnumerable<DetectedFolder>> FromHeroicPrefixesAsync(CancellationToken cancellationToken)
    {
        var prefixes = await _heroic.GetWinePrefixesAsync(cancellationToken).ConfigureAwait(false);
        return prefixes
            .SelectMany(prefix => new[] { prefix, FileSystem.Path.Combine(prefix, "pfx") })
            .Select(prefix => FileSystem.Path.Combine(prefix, "drive_c", "users"))
            .Where(FileSystem.Directory.Exists)
            .SelectMany(users => FileSystem.Directory.EnumerateDirectories(users).Order(StringComparer.Ordinal))
            .Select(user => new DetectedFolder(
                FileSystem.Path.Combine(user, "AppData", "LocalLow", QuasimorphGame.Company, QuasimorphGame.Name),
                DetectionSource.HeroicWinePrefix));
    }

    private IEnumerable<DetectedFolder> FromUnityDefault()
    {
        var configHome = _environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        if (string.IsNullOrEmpty(configHome) || !FileSystem.Path.IsPathFullyQualified(configHome))
        {
            var home = _environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(home))
            {
                return [];
            }

            configHome = FileSystem.Path.Combine(home, ".config");
        }

        return
        [
            new DetectedFolder(
                FileSystem.Path.Combine(configHome, "unity3d", QuasimorphGame.Company, QuasimorphGame.Name),
                DetectionSource.UnityNativeDefault),
        ];
    }
}