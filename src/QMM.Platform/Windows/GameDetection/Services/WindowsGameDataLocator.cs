using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.GameDetection.Abstractions;
using QMM.Core.GameDetection.Models;
using QMM.Core.Host.Abstractions;
using QMM.Platform.Shared.GameDetection.Services;

namespace QMM.Platform.Windows.GameDetection.Services;

/// <summary>
/// Finds the game data folder on Windows: <c>%USERPROFILE%\AppData\LocalLow\Magnum Scriptum LTD\Quasimorph</c>
/// (verified on a GOG install).
/// </summary>
public sealed class WindowsGameDataLocator : FolderLocatorBase, IGameDataLocator
{
    private readonly ISystemEnvironment _environment;

    public WindowsGameDataLocator(
        IFileSystem fileSystem,
        ISystemEnvironment environment,
        ILogger<WindowsGameDataLocator> logger)
        : base(fileSystem, logger)
    {
        ArgumentNullException.ThrowIfNull(environment);
        _environment = environment;
    }

    /// <inheritdoc />
    protected override StringComparer PathComparer => StringComparer.OrdinalIgnoreCase;

    /// <inheritdoc />
    public Task<IReadOnlyList<DetectedFolder>> FindAsync(CancellationToken cancellationToken = default) =>
        CollectAsync([Source("LocalLow", FromLocalLow)], cancellationToken);

    private IEnumerable<DetectedFolder> FromLocalLow()
    {
        var profile = _environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return string.IsNullOrEmpty(profile)
            ? []
            :
            [
                new DetectedFolder(
                    FileSystem.Path.Combine(profile, "AppData", "LocalLow", QuasimorphGame.Company, QuasimorphGame.Name),
                    DetectionSource.WindowsLocalLow),
            ];
    }
}