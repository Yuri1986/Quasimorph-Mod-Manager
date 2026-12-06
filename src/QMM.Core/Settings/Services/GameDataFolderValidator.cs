using System.IO.Abstractions;

using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Game data folder: holds <c>modprefs.json</c> or <c>Player.log</c>.
/// </summary>
public sealed class GameDataFolderValidator : FolderSettingValidatorBase
{
    public GameDataFolderValidator(IFileSystem fileSystem)
        : base(fileSystem)
    {
    }

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.GameDataFolder;

    /// <inheritdoc />
    public override string DisplayName => "Game data folder";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var folder = settings.GameDataFolder;
        return CheckExistingFolder(folder) is { } failure
            ? failure
            : FileSystem.File.Exists(FileSystem.Path.Combine(folder!, "modprefs.json"))
            || FileSystem.File.Exists(FileSystem.Path.Combine(folder!, "Player.log"))
                ? Valid()
                : Invalid($"{folder} contains neither modprefs.json nor Player.log");
    }
}