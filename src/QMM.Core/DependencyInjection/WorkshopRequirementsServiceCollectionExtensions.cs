using Microsoft.Extensions.DependencyInjection;

using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Models;
using QMM.Core.WorkshopRequirements.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers reading required items from Workshop pages over HTTP (issue #39). Needs <c>AddQmmCore()</c> for the named
/// HTTP client and <see cref="TimeProvider" />.
/// </summary>
public static class WorkshopRequirementsServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IWorkshopRequiredItemsResolver" /> and its parts with the production
    /// <see cref="WorkshopRequirementsOptions" />.
    /// </summary>
    public static IServiceCollection AddQmmWorkshopRequirements(this IServiceCollection services)
    {
        services.AddSingleton(new WorkshopRequirementsOptions());
        // Singleton: an HTTP client (CLAUDE.md); its IHttpRequestTimeout creates a factory client per request.
        services.AddSingleton<IWorkshopRequiredItemsClient, WorkshopRequiredItemsClient>();
        // Transient: no state, nothing to dispose.
        services.AddTransient<IWorkshopRequiredItemsPageParser, WorkshopRequiredItemsPageParser>();
        services.AddTransient<IWorkshopRequiredItemsResolver, WorkshopRequiredItemsResolver>();
        return services;
    }
}