using Microsoft.Extensions.DependencyInjection;

using QMM.App.Logging.Abstractions;
using QMM.App.Logging.Services;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the app's part of logging (F03): unhandled-exception logging.
/// </summary>
public static class AppLoggingServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IUnhandledExceptionLogger" />. Needs <c>AddQmmPlatformLogging</c>.
    /// </summary>
    public static IServiceCollection AddQmmAppLogging(this IServiceCollection services)
    {
        // Singleton: holds event subscriptions (disposable).
        services.AddSingleton<UnhandledExceptionLogger>();
        services.AddSingleton<IUnhandledExceptionLogger>(provider =>
            provider.GetRequiredService<UnhandledExceptionLogger>());
        return services;
    }
}