using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using QMM.Core.Authors.Abstractions;
using QMM.Core.Authors.Models;
using QMM.Core.Authors.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the mod author lookup of the details panel. Needs <c>AddQmmCore()</c> (HTTP), <c>AddQmmWorkshop()</c>,
/// <c>AddQmmWorkshopApi()</c> and <c>AddQmmLibrary()</c>.
/// </summary>
public static class AuthorsServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IModAuthorResolver" /> with one <see cref="IModSourceAuthorResolver" /> per source kind, and the
    /// Steam profile client the Workshop one uses.
    /// </summary>
    public static IServiceCollection AddQmmAuthors(this IServiceCollection services)
    {
        services.AddSingleton(new ModAuthorOptions());
        services.AddTransient<ISteamProfileParser, SteamProfileParser>();
        // Transient: no state, nothing to dispose; IHttpRequestTimeout creates a factory client per request.
        services.AddTransient<ISteamProfileClient, SteamProfileClient>();
        // One resolver per source kind with authors of its own, asked in this order. Singleton: the Workshop one keeps
        // the authors it read for the run.
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IModSourceAuthorResolver, WorkshopAuthorResolver>());
        services.TryAddEnumerable(ServiceDescriptor.Transient<IModSourceAuthorResolver, GitHubAuthorResolver>());
        services.AddTransient<IModAuthorResolver, ModAuthorResolver>();
        return services;
    }
}