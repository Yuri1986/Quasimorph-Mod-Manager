using System.IO.Abstractions;

using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Game folder: holds <c>Quasimorph_Data</c> plus <c>Quasimorph.exe</c> (the GOG Windows build, also under Wine) or
/// <c>Quasimorph.x86_64</c> (a native Linux build), or a <c>Quasimorph.app</c> bundle (macOS, unverified).
/// </summary>
public sealed class GameFolderValidator(IFileSystem fileSystem) : FolderSettingValidatorBase(fileSystem)
{
    private static readonly string[] Executables = ["Quasimorph.exe", "Quasimorph.x86_64"];

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.GameFolder;

    /// <inheritdoc />
    protected override string DisplayName => "Game folder";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var folder = settings.GameFolder;
        if (CheckExistingFolder(folder) is { } failure)
        {
            return failure;
        }

        var hasWindowsOrLinuxBuild =
            FileSystem.Directory.Exists(FileSystem.Path.Combine(folder!, "Quasimorph_Data"))
            && Executables.Any(name => FileSystem.File.Exists(FileSystem.Path.Combine(folder!, name)));
        var hasMacBundle = FileSystem.Directory.Exists(FileSystem.Path.Combine(folder!, "Quasimorph.app"));

        return hasWindowsOrLinuxBuild || hasMacBundle
            ? Valid()
            : Invalid($"{folder} doesn't contain Quasimorph.exe and Quasimorph_Data");
    }
}