using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;
using QMM.Core.Storage.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers settings (F02).
/// </summary>
public static class SettingsServiceCollectionExtensions
{
    /// <summary>
    /// Adds the layered settings configuration, <c>IOptionsMonitor&lt;QmmSettings&gt;</c>, the store, one validator
    /// per setting and the validation service. Needs <c>AddQmmCore</c>, <c>AddQmmAppData</c>, an
    /// <c>ISystemEnvironment</c> and an <c>SteamCmdPlatform</c>.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="settingArguments">The <c>--Name=value</c> command-line arguments.</param>
    public static IServiceCollection AddQmmSettings(
        this IServiceCollection services,
        IReadOnlyList<string> settingArguments)
    {
        services.AddSingleton(new SettingArguments(settingArguments));
        services.AddTransient<ISettingsDefaults, SettingsDefaults>();
        services.AddTransient<ISettingsConfigurationFactory, SettingsConfigurationFactory>();
        // Singletons: the reader keeps the last result; the configuration root is disposable and shared; the store
        // owns the lock that serializes updates.
        // The logging pipeline is built from the settings, so the reader's store must not need a logger, or building
        // the configuration would wait for itself. The reader only loads, and loading logs nothing.
        services.AddSingleton<ISettingsFileReader>(provider => ActivatorUtilities.CreateInstance<SettingsFileReader>(
            provider,
            ActivatorUtilities.CreateInstance<JsonFileStore<SettingsFile>>(
                provider,
                NullLogger<JsonFileStore<SettingsFile>>.Instance)));
        services.AddSingleton(provider => provider.GetRequiredService<ISettingsConfigurationFactory>().Create());
        services.AddSingleton<IConfiguration>(provider => provider.GetRequiredService<IConfigurationRoot>());
        services.AddSingleton<ISettingsStore, SettingsStore>();

        services.AddOptions<QmmSettings>()
            .Configure<IConfigurationRoot>((settings, configuration) => configuration.Bind(settings));
        services.AddSingleton<IOptionsChangeTokenSource<QmmSettings>>(provider =>
            new ConfigurationChangeTokenSource<QmmSettings>(provider.GetRequiredService<IConfigurationRoot>()));

        services.AddTransient<IModsFolderResolver, ModsFolderResolver>();
        services.AddTransient<IWriteAccessProbe, WriteAccessProbe>();
        services.AddTransient<ISettingsValidationService, SettingsValidationService>();
        services.AddTransient<IMissingFolderCreator, MissingFolderCreator>();
        // Replaced by the protected token storage in F17.
        services.AddTransient<IGitHubTokenStatus, UnsetGitHubTokenStatus>();
        AddValidators(services);
        return services;
    }

    private static void AddValidators(IServiceCollection services)
    {
        services.AddTransient<ISettingValidator, GameFolderValidator>();
        services.AddTransient<ISettingValidator, ModsFolderValidator>();
        services.AddTransient<ISettingValidator, GameDataFolderValidator>();
        services.AddTransient<ISettingValidator, SteamCmdFolderValidator>();
        services.AddTransient<ISettingValidator, SteamCmdBusyRetriesValidator>();
        services.AddTransient<ISettingValidator, GameProcessNamesValidator>();
        services.AddTransient<ISettingValidator, WorkshopStartPageValidator>();
        services.AddTransient<ISettingValidator, LogFolderValidator>();
        services.AddTransient<ISettingValidator, LogFileSizeLimitValidator>();
        services.AddTransient<ISettingValidator, LogRetentionDaysValidator>();
        services.AddTransient<ISettingValidator>(_ => new EnumSettingValidator<ModFolderNaming>(
            SettingKey.ModFolderNaming, "Mod folder naming", settings => settings.ModFolderNaming));
        services.AddTransient<ISettingValidator>(_ => new EnumSettingValidator<ThemeSetting>(
            SettingKey.Theme, "Theme", settings => settings.Theme));
        services.AddTransient<ISettingValidator>(_ => new EnumSettingValidator<AccentSetting>(
            SettingKey.Accent, "Accent colour", settings => settings.Accent));
        services.AddTransient<ISettingValidator>(_ => new EnumSettingValidator<LogLevelSetting>(
            SettingKey.LogLevel, "Log level", settings => settings.LogLevel));
        services.AddTransient<ISettingValidator>(_ => new EnumSettingValidator<QmmUpdateChannel>(
            SettingKey.QmmUpdateChannel, "QMM update channel", settings => settings.QmmUpdateChannel));
        foreach (var (key, displayName) in (IEnumerable<(SettingKey, string)>)
                 [
                     (SettingKey.LaunchCommand, "Launch command"),
                     (SettingKey.GitHubToken, "GitHub token"),
                     (SettingKey.CheckQmmUpdatesOnStartup, "Check for QMM updates on startup"),
                     (SettingKey.CheckModUpdatesOnStartup, "Check for mod updates on startup"),
                 ])
        {
            services.AddTransient<ISettingValidator>(_ => new NoRuleSettingValidator(key, displayName));
        }
    }
}