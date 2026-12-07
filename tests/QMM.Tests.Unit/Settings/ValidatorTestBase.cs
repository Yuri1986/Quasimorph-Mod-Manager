using NSubstitute;

using QMM.Core.Http.Services;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;
using QMM.Core.SteamCmd.Models;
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
    }

    protected IWriteAccessProbe Probe { get; } = Substitute.For<IWriteAccessProbe>();

    protected ISettingsCatalog Catalog { get; } = new SettingsCatalog();

    protected SteamCmdPlatform SteamCmd { get; set; } = new("steamcmd.sh", new Uri("https://steamcmd.invalid/steamcmd.tar.gz"), null);

    /// <summary>
    /// Returns the validator for <paramref name="key" />, built like the container builds it.
    /// </summary>
    protected ISettingValidator Validator(SettingKey key) => key switch
    {
        SettingKey.GameFolder => new GameFolderValidator(FileSystem, Catalog),
        SettingKey.ModsFolder => new ModsFolderValidator(FileSystem, new ModsFolderResolver(FileSystem), Probe, Catalog),
        SettingKey.GameDataFolder => new GameDataFolderValidator(FileSystem, Catalog),
        SettingKey.SteamCmdFolder => new SteamCmdFolderValidator(FileSystem, SteamCmd, Catalog),
        SettingKey.SteamCmdBusyRetries => new SteamCmdBusyRetriesValidator(Catalog),
        SettingKey.GameProcessNames => new GameProcessNamesValidator(Catalog),
        SettingKey.ModFolderNaming => new EnumSettingValidator<ModFolderNaming>(key, settings => settings.ModFolderNaming, Catalog),
        SettingKey.WorkshopStartPage => new WorkshopStartPageValidator(new WorkshopUrls(new QueryStringReader()), Catalog),
        SettingKey.LogFolder => new LogFolderValidator(FileSystem, Probe, Catalog),
        SettingKey.LogFileSizeLimitBytes => new LogFileSizeLimitValidator(Catalog),
        SettingKey.LogRetentionDays => new LogRetentionDaysValidator(Catalog),
        SettingKey.LogLevel => new EnumSettingValidator<LogLevelSetting>(key, settings => settings.LogLevel, Catalog),
        SettingKey.Theme => new EnumSettingValidator<ThemeSetting>(key, settings => settings.Theme, Catalog),
        SettingKey.Accent => new EnumSettingValidator<AccentSetting>(key, settings => settings.Accent, Catalog),
        SettingKey.QmmUpdateChannel => new EnumSettingValidator<QmmUpdateChannel>(key, settings => settings.QmmUpdateChannel, Catalog),
        _ => new NoRuleSettingValidator(key),
    };

    protected SettingValidationResult Validate(SettingKey key, QmmSettings settings) => Validator(key).Validate(settings);
}