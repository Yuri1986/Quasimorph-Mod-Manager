using Microsoft.Extensions.DependencyInjection;

using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Models;
using QMM.Core.WorkshopRequirements.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers reading required items from Workshop pages over HTTP (issue #39). Needs <c>AddQmmCore()</c> for the named
/// HTTP client and <see cref="TimeProvider" />, and <c>AddQmmWorkshop()</c> for the Workshop address rules.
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
        // Transient: no state, nothing to dispose; the client's IHttpRequestTimeout creates a factory client per
        // request, and the pooled handlers live in the singleton IHttpClientFactory.
        services.AddTransient<IWorkshopRequiredItemsClient, WorkshopRequiredItemsClient>();
        services.AddTransient<IWorkshopRequiredItemsPageParser, WorkshopRequiredItemsPageParser>();
        services.AddTransient<IWorkshopRequiredItemsResolver, WorkshopRequiredItemsResolver>();
        return services;
    }
}