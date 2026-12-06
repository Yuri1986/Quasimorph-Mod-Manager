using Microsoft.Extensions.DependencyInjection;

using QMM.App.DesktopIntegration.Services;
using QMM.App.DesktopIntegration.ViewModels;
using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.DesktopIntegration.Models;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers what QMM's own desktop entries need from the app (ADR 0014): the icon and the running executable.
/// </summary>
public static class AppDesktopIntegrationServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IApplicationIcon" /> and <see cref="DesktopIntegrationViewModel" /> (transient: no shared state)
    /// and the <see cref="ApplicationExecutable" />, as an instance.
    /// </summary>
    public static IServiceCollection AddQmmAppDesktopIntegration(this IServiceCollection services)
    {
        services.AddTransient<IApplicationIcon, EmbeddedApplicationIcon>();
        services.AddTransient<DesktopIntegrationViewModel>();
        services.AddSingleton(new ApplicationExecutable(Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "QMM")));
        return services;
    }
}