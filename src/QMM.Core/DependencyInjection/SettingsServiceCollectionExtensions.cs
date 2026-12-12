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
        // Singletons: the hand-off carries the store's saved content to the reader; the rejected overrides are kept for the
        // startup log and the status bar; the reader keeps the last result; the configuration root is disposable and shared; the store
        // owns the lock that serializes updates.
        // The logging pipeline is built from the settings, so the reader's store must not need a logger, or building
        // the configuration would wait for itself. The reader only loads, and loading logs nothing.
        services.AddSingleton<ISavedSettingsHandoff, SavedSettingsHandoff>();
        // A value computed once and immutable; every validator takes it (see SettingsCatalog).
        services.AddSingleton<ISettingsCatalog, SettingsCatalog>();
        services.AddSingleton<IRejectedSettingOverrides, RejectedSettingOverrides>();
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
        AddEnumValidator(services, SettingKey.ModFolderNaming, settings => settings.ModFolderNaming);
        AddEnumValidator(services, SettingKey.Theme, settings => settings.Theme);
        AddEnumValidator(services, SettingKey.Accent, settings => settings.Accent);
        AddEnumValidator(services, SettingKey.LogLevel, settings => settings.LogLevel);
        AddEnumValidator(services, SettingKey.QmmUpdateChannel, settings => settings.QmmUpdateChannel);
        foreach (var key in (IEnumerable<SettingKey>)
                 [
                     SettingKey.LaunchCommand,
                     SettingKey.GitHubToken,
                     SettingKey.CheckQmmUpdatesOnStartup,
                     SettingKey.CheckModUpdatesOnStartup,
                 ])
        {
            services.AddTransient<ISettingValidator>(_ => new NoRuleSettingValidator(key));
        }
    }

    private static void AddEnumValidator<TEnum>(
        IServiceCollection services,
        SettingKey key,
        Func<QmmSettings, TEnum> selector)
        where TEnum : struct, Enum =>
        services.AddTransient<ISettingValidator>(provider =>
            new EnumSettingValidator<TEnum>(key, selector, provider.GetRequiredService<ISettingsCatalog>()));
}