using Microsoft.Extensions.DependencyInjection;

using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;
using QMM.Core.WorkshopApi.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the Steam Web API client (F12). Needs <c>AddQmmCore()</c> for the named HTTP client.
/// </summary>
public static class WorkshopApiServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IWorkshopApiClient" /> with the production <see cref="WorkshopApiOptions" />.
    /// </summary>
    public static IServiceCollection AddQmmWorkshopApi(this IServiceCollection services)
    {
        services.AddSingleton(new WorkshopApiOptions());
        // Transient: no state, nothing to dispose; the transport's IHttpRequestTimeout creates a factory client per
        // request, and the pooled handlers live in the singleton IHttpClientFactory.
        services.AddTransient<IWorkshopApiTransport, SteamWebApiTransport>();
        services.AddTransient<IWorkshopApiClient, WorkshopApiClient>();
        return services;
    }
}