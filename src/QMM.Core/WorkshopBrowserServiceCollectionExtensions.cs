using Microsoft.Extensions.DependencyInjection;

using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Core;

/// <summary>
/// Registers the Workshop browser's URL rules (F19): page classification, the navigation restriction and the page
/// message parser.
/// </summary>
public static class WorkshopBrowserServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IWorkshopPageClassifier" />, <see cref="IWorkshopNavigationPolicy" /> and
    /// <see cref="IWorkshopPageMessageParser" />.
    /// </summary>
    public static IServiceCollection AddQmmWorkshopBrowser(this IServiceCollection services)
    {
        // Transient: no state.
        services.AddTransient<IWorkshopPageClassifier, WorkshopPageClassifier>();
        services.AddTransient<IWorkshopNavigationPolicy, WorkshopNavigationPolicy>();
        services.AddTransient<IWorkshopPageMessageParser, WorkshopPageMessageParser>();
        return services;
    }
}