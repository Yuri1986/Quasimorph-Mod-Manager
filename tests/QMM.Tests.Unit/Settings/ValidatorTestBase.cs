using NSubstitute;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.Workshop.Services;

namespace QMM.Tests.Unit.Settings;

/// <summary>
/// Validators over the fake file system. <see cref="Probe" /> reports every folder writable unless a test says no.
/// </summary>
public abstract class ValidatorTestBase : SettingsTestBase
{
    protected ValidatorTestBase()
    {
        Probe.CanWrite(Arg.Any<string>()).Returns(true);
        SteamCmd.ExecutableName.Returns("steamcmd.sh");
    }

    protected IWriteAccessProbe Probe { get; } = Substitute.For<IWriteAccessProbe>();

    protected ISteamCmdPlatform SteamCmd { get; } = Substitute.For<ISteamCmdPlatform>();

    /// <summary>
    /// Returns the validator for <paramref name="key" />, built like the container builds it.
    /// </summary>
    protected ISettingValidator Validator(SettingKey key) => key switch
    {
        SettingKey.GameFolder => new GameFolderValidator(FileSystem),
        SettingKey.ModsFolder => new ModsFolderValidator(FileSystem, new ModsFolderResolver(FileSystem), Probe),
        SettingKey.GameDataFolder => new GameDataFolderValidator(FileSystem),
        SettingKey.SteamCmdFolder => new SteamCmdFolderValidator(FileSystem, SteamCmd),
        SettingKey.GameProcessNames => new GameProcessNamesValidator(),
        SettingKey.ModFolderNaming => new EnumSettingValidator<ModFolderNaming>(
            key, "Mod folder naming", settings => settings.ModFolderNaming),
        SettingKey.WorkshopStartPage => new WorkshopStartPageValidator(new WorkshopUrls()),
        SettingKey.LogFolder => new LogFolderValidator(FileSystem, Probe),
        SettingKey.LogFileSizeLimitBytes => new LogFileSizeLimitValidator(),
        SettingKey.LogRetentionDays => new LogRetentionDaysValidator(),
        SettingKey.LogLevel => new EnumSettingValidator<LogLevelSetting>(key, "Log level", settings => settings.LogLevel),
        SettingKey.Theme => new EnumSettingValidator<ThemeSetting>(key, "Theme", settings => settings.Theme),
        SettingKey.Accent => new EnumSettingValidator<AccentSetting>(key, "Accent colour", settings => settings.Accent),
        SettingKey.QmmUpdateChannel => new EnumSettingValidator<QmmUpdateChannel>(
            key, "QMM update channel", settings => settings.QmmUpdateChannel),
        _ => new NoRuleSettingValidator(key, key.ToString()),
    };

    protected SettingValidationResult Validate(SettingKey key, QmmSettings settings) => Validator(key).Validate(settings);
}