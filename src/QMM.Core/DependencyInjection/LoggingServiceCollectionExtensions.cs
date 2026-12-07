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
    /// Adds file naming, folder selection, the run's log session, retention cleanup, the log feed and the startup
    /// entries. Needs <c>AddQmmCore</c>, <c>AddQmmAppData</c>, <c>AddQmmSettings</c>, an <c>IRuntimeInfo</c> and an
    /// <c>IGitHubTokenStatus</c> (<c>AddQmmGitHub</c>).
    /// </summary>
    public static IServiceCollection AddQmmLogging(this IServiceCollection services)
    {
        services.AddTransient<ILogFileNaming, LogFileNaming>();
        services.AddTransient<ILogTargetSelector, LogTargetSelector>();
        services.AddTransient<ILogRetentionCleaner, LogRetentionCleaner>();
        services.AddTransient<IStartupLogWriter, StartupLogWriter>();
        services.AddTransient<ILoggingStartup, LoggingStartup>();
        // Singletons: the session is computed once per run; the feed holds the recent entries.
        services.AddSingleton<ILogSession, LogSession>();
        services.AddSingleton<LogFeed>();
        services.AddSingleton<ILogFeed>(provider => provider.GetRequiredService<LogFeed>());
        services.AddSingleton<ILogFeedWriter>(provider => provider.GetRequiredService<LogFeed>());
        return services;
    }
}