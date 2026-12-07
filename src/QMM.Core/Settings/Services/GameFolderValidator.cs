using System.IO.Abstractions;

using QMM.Core.GameDetection.Models;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Game folder: holds <c>Quasimorph_Data</c> plus <c>Quasimorph.exe</c> (the GOG Windows build, also under Wine) or
/// <c>Quasimorph.x86_64</c> (a native Linux build).
/// </summary>
public sealed class GameFolderValidator : FolderSettingValidatorBase
{
    private static readonly string[] Executables = [QuasimorphGame.WindowsExecutable, QuasimorphGame.LinuxExecutable];

    public GameFolderValidator(IFileSystem fileSystem)
        : base(fileSystem)
    {
    }

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.GameFolder;

    /// <inheritdoc />
    public override string DisplayName => "Game folder";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var folder = settings.GameFolder;
        if (CheckExistingFolder(folder) is { } failure)
        {
            return failure;
        }

        var hasGame =
            FileSystem.Directory.Exists(FileSystem.Path.Combine(folder!, QuasimorphGame.DataFolder))
            && Executables.Any(name => FileSystem.File.Exists(FileSystem.Path.Combine(folder!, name)));

        return hasGame
            ? Valid()
            : Invalid(
                $"{folder} doesn't contain {QuasimorphGame.DataFolder} with {QuasimorphGame.WindowsExecutable} or {QuasimorphGame.LinuxExecutable}");
    }
}