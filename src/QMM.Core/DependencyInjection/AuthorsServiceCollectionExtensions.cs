using Microsoft.Extensions.DependencyInjection;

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
    /// Adds <see cref="IModAuthorResolver" /> and the Steam profile client it uses.
    /// </summary>
    public static IServiceCollection AddQmmAuthors(this IServiceCollection services)
    {
        services.AddSingleton(new ModAuthorOptions());
        services.AddTransient<ISteamProfileParser, SteamProfileParser>();
        // Transient: no state, nothing to dispose; IHttpRequestTimeout creates a factory client per request.
        services.AddTransient<ISteamProfileClient, SteamProfileClient>();
        // Singleton: it keeps the Workshop authors it read for the run.
        services.AddSingleton<IModAuthorResolver, ModAuthorResolver>();
        return services;
    }
}