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
        // Singletons: API clients (CLAUDE.md); the transport's IHttpRequestTimeout creates a factory client per request.
        services.AddSingleton<IWorkshopApiTransport, SteamWebApiTransport>();
        services.AddSingleton<IWorkshopApiClient, WorkshopApiClient>();
        return services;
    }
}