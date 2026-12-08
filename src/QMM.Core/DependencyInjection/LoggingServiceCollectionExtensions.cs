using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers QMM.Core's logging services (F03). The logging pipeline itself (Serilog) is added by
/// <c>AddQmmPlatformLogging</c>.
/// </summary>
public static class LoggingServiceCollectionExtensions
{
    /// <summary>
    /// Adds file naming, folder selection, the run's log session, retention cleanup, the log feed, the startup entries
    /// and starting a new log file. Needs <c>AddQmmCore</c>, <c>AddQmmAppData</c>, <c>AddQmmSettings</c>, an
    /// <c>IRuntimeInfo</c>, an <c>IGitHubTokenStatus</c> (<c>AddQmmGitHub</c>) and an <c>ILogFileSwitcher</c>
    /// (<c>AddQmmPlatformLogging</c>).
    /// </summary>
    public static IServiceCollection AddQmmLogging(this IServiceCollection services)
    {
        services.AddTransient<ILogFileNaming, LogFileNaming>();
        services.AddTransient<ILogTargetSelector, LogTargetSelector>();
        services.AddTransient<ILogRetentionCleaner, LogRetentionCleaner>();
        services.AddTransient<IStartupLogWriter, StartupLogWriter>();
        services.AddTransient<ILoggingStartup, LoggingStartup>();
        services.AddTransient<INewLogFileStarter, NewLogFileStarter>();
        // Singletons: the session is computed once per run; the feed holds the recent entries.
        services.AddSingleton<ILogSession, LogSession>();
        services.AddSingleton<LogFeed>();
        services.AddSingleton<ILogFeed>(provider => provider.GetRequiredService<LogFeed>());
        services.AddSingleton<ILogFeedWriter>(provider => provider.GetRequiredService<LogFeed>());
        return services;
    }
}