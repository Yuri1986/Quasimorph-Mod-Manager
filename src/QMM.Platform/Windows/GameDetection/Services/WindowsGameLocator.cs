using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.GameDetection.Abstractions;
using QMM.Core.GameDetection.Models;
using QMM.Core.Host.Abstractions;
using QMM.Platform.Shared.GameDetection.Models;
using QMM.Platform.Shared.GameDetection.Services;

namespace QMM.Platform.Windows.GameDetection.Services;

/// <summary>
/// Finds the game on Windows: the two GOG registry keys (value <c>path</c>), then the common GOG folders on every
/// fixed drive and under <c>%ProgramFiles(x86)%</c>.
/// </summary>
public sealed class WindowsGameLocator : FolderLocatorBase, IGameLocator
{
    private const string RegistryValue = "path";

    private static readonly string[] RegistryKeys =
    [
        $@"SOFTWARE\WOW6432Node\GOG.com\Games\{QuasimorphGame.GogProductId}",
        $@"SOFTWARE\GOG.com\Games\{QuasimorphGame.GogProductId}",
    ];

    private readonly IRegistryReader _registry;
    private readonly IDriveEnumerator _drives;
    private readonly ISystemEnvironment _environment;

    public WindowsGameLocator(
        IFileSystem fileSystem,
        IRegistryReader registry,
        IDriveEnumerator drives,
        ISystemEnvironment environment,
        ILogger<WindowsGameLocator> logger)
        : base(fileSystem, logger)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(drives);
        ArgumentNullException.ThrowIfNull(environment);
        _registry = registry;
        _drives = drives;
        _environment = environment;
    }

    /// <inheritdoc />
    protected override StringComparer PathComparer => StringComparer.OrdinalIgnoreCase;

    /// <inheritdoc />
    public Task<IReadOnlyList<DetectedFolder>> FindAsync(CancellationToken cancellationToken = default) =>
        CollectAsync(
            [
                .. RegistryKeys.Select(key => Source($@"HKLM\{key}", () => FromRegistry(key))),
                Source("common GOG folders", FromCommonFolders),
            ],
            cancellationToken);

    private IEnumerable<DetectedFolder> FromRegistry(string key) =>
        _registry.GetLocalMachineString(key, RegistryValue) is { Length: > 0 } path
            ? [new DetectedFolder(path, DetectionSource.GogRegistry)]
            : [];

    private IEnumerable<DetectedFolder> FromCommonFolders()
    {
        var folders = new List<string>();
        foreach (var root in _drives.GetFixedDriveRoots())
        {
            folders.Add(FileSystem.Path.Combine(root, "GOG", QuasimorphGame.Name));
            folders.Add(FileSystem.Path.Combine(root, "GOG Games", QuasimorphGame.Name));
            folders.Add(FileSystem.Path.Combine(root, "Program Files (x86)", "GOG Galaxy", "Games", QuasimorphGame.Name));
        }

        var programFilesX86 = _environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        if (!string.IsNullOrEmpty(programFilesX86))
        {
            folders.Add(FileSystem.Path.Combine(programFilesX86, "GOG Galaxy", "Games", QuasimorphGame.Name));
        }

        return folders.Select(folder => new DetectedFolder(folder, DetectionSource.CommonFolder));
    }
}