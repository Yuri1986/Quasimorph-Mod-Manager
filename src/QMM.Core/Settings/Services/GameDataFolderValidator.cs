using System.IO.Abstractions;

using QMM.Core.GameDetection.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Game data folder: holds <c>modprefs.json</c> or <c>Player.log</c>.
/// </summary>
public sealed class GameDataFolderValidator : FolderSettingValidatorBase
{
    public GameDataFolderValidator(IFileSystem fileSystem, ISettingsCatalog catalog)
        : base(fileSystem, catalog)
    {
    }

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.GameDataFolder;

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var folder = settings.GameDataFolder;
        return CheckExistingFolder(folder) is { } failure
            ? failure
            : FileSystem.File.Exists(FileSystem.Path.Combine(folder!, QuasimorphGame.ModPrefsFileName))
            || FileSystem.File.Exists(FileSystem.Path.Combine(folder!, QuasimorphGame.PlayerLogFileName))
                ? Valid()
                : Invalid($"{folder} contains neither {QuasimorphGame.ModPrefsFileName} nor {QuasimorphGame.PlayerLogFileName}");
    }
}