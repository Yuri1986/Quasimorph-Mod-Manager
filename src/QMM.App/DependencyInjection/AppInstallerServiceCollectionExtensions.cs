using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Installer.Models;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers what the installer's entry in the system's list of installed apps needs from the app (ADR 0014).
/// </summary>
public static class AppInstallerServiceCollectionExtensions
{
    /// <summary>
    /// Adds the <see cref="ApplicationFolder" /> the running executable was started from, as an instance.
    /// </summary>
    public static IServiceCollection AddQmmAppInstaller(this IServiceCollection services)
    {
        services.AddSingleton(new ApplicationFolder(AppContext.BaseDirectory));
        return services;
    }
}