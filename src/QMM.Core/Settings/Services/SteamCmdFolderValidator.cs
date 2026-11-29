using System.IO.Abstractions;

using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Core.Settings.Services;

/// <summary>
/// SteamCMD folder: holds the OS's SteamCMD executable (<c>steamcmd.exe</c> / <c>steamcmd.sh</c>).
/// </summary>
public sealed class SteamCmdFolderValidator : FolderSettingValidatorBase
{
    private readonly ISteamCmdPlatform _platform;

    public SteamCmdFolderValidator(IFileSystem fileSystem, ISteamCmdPlatform platform)
        : base(fileSystem)
    {
        ArgumentNullException.ThrowIfNull(platform);
        _platform = platform;
    }

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.SteamCmdFolder;

    /// <inheritdoc />
    protected override string DisplayName => "SteamCMD folder";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var folder = settings.SteamCmdFolder;
        return CheckExistingFolder(folder) is { } failure
            ? failure
            : FileSystem.File.Exists(FileSystem.Path.Combine(folder!, _platform.ExecutableName))
            ? Valid()
            : Invalid($"{folder} doesn't contain {_platform.ExecutableName}");
    }
}