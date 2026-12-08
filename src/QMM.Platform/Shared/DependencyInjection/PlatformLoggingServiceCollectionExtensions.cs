using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using QMM.Core.Host.Abstractions;
using QMM.Core.Logging.Abstractions;
using QMM.Platform.Shared.Host.Services;
using QMM.Platform.Shared.Logging.Services;

using Serilog.Core;
using Serilog.Extensions.Logging;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers the logging pipeline (F03): Serilog behind <c>ILogger&lt;T&gt;</c>.
/// </summary>
public static class PlatformLoggingServiceCollectionExtensions
{
    /// <summary>
    /// Adds Serilog as the only logging provider, the settings-driven level switch, the log feed sink, the flusher and
    /// <see cref="IRuntimeInfo" />. Needs <c>AddQmmLogging</c>. The Serilog logger is created with
    /// <c>new LoggerConfiguration()</c> when the provider is first resolved (it needs the settings, which live in the
    /// container), and the provider disposes it (<c>dispose: true</c>). No static <c>Log.Logger</c>.
    /// </summary>
    public static IServiceCollection AddQmmPlatformLogging(this IServiceCollection services)
    {
        services.AddTransient<IRuntimeInfo, RuntimeInfo>();

        // Serilog's level switch decides; MEL passes everything on.
        services.AddLogging(builder => builder.ClearProviders().SetMinimumLevel(LogLevel.Trace));
        // Singletons: the switch holds a settings subscription; the file sink holds the open file; the feed sink feeds
        // the shared feed for the whole run; the provider owns the logger. The file sink comes first, as before.
        services.AddSingleton<SettingsLevelSwitch>();
        services.AddSingleton<LoggingLevelSwitch>(provider => provider.GetRequiredService<SettingsLevelSwitch>());
        services.AddSingleton<LogFileSink>();
        services.AddSingleton<ILogEventSink>(provider => provider.GetRequiredService<LogFileSink>());
        services.AddSingleton<ILogFileSwitcher>(provider => provider.GetRequiredService<LogFileSink>());
        services.AddSingleton<ILogEventSink, LogFeedSink>();
        services.AddTransient<SerilogLoggerBuilder>();
        services.AddSingleton(provider =>
            new SerilogLoggerProvider(provider.GetRequiredService<SerilogLoggerBuilder>().Build(), dispose: true));
        services.AddSingleton<ILoggerProvider>(provider => provider.GetRequiredService<SerilogLoggerProvider>());
        services.AddTransient<ILogFlusher, SerilogLogFlusher>();
        return services;
    }
}