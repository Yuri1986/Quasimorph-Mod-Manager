using System.Net.Http.Headers;

using Microsoft.Extensions.DependencyInjection;

using QMM.Core.AppData.Abstractions;
using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Abstractions;
using QMM.Core.Http.Models;
using QMM.Core.Http.Services;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Services;
using QMM.Core.Time.Abstractions;
using QMM.Core.Time.Services;
using QMM.Core.Versioning.Abstractions;
using QMM.Core.Versioning.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers QMM.Core's infrastructure services (F01).
/// </summary>
public static class CoreServiceCollectionExtensions
{
    /// <summary>
    /// Adds the clock, the time provider, version, user agent, the GitHub address rules, named HTTP client with the per-request timeout, the
    /// query-string reader, the JSON file store and the shared file helpers (atomic writer, free-name finder,
    /// case-insensitive file finder, limited stream copier, folder copier, path containment).
    /// </summary>
    public static IServiceCollection AddQmmCore(this IServiceCollection services)
    {
        services.AddTransient<IClock, SystemClock>();
        // Timers and delays (countdowns); the system instance is shared and needs no disposing.
        services.AddSingleton(TimeProvider.System);
        // Singletons: both compute a value once (shared state).
        services.AddSingleton<IVersionProvider, AssemblyVersionProvider>();
        services.AddSingleton<IUserAgent, UserAgent>();
        // The GitHub address rules: the user agent names QMM's repository page, so every container needs them.
        services.AddTransient<IGitHubUrls, GitHubUrls>();
        services.AddTransient<IAtomicFileWriter, AtomicFileWriter>();
        services.AddTransient<IFreePathFinder, FreePathFinder>();
        services.AddTransient<ICaseInsensitiveFileFinder, CaseInsensitiveFileFinder>();
        services.AddTransient<ILimitedStreamCopier, LimitedStreamCopier>();
        services.AddTransient<IFolderCopier, FolderCopier>();
        // Needs an IAppDataLocation from QMM.Platform for the OS's case rule.
        services.AddTransient<IPathContainment, PathContainment>();
        services.AddTransient(typeof(IJsonFileStore<>), typeof(JsonFileStore<>));
        services.AddTransient<IHttpRequestTimeout, HttpRequestTimeout>();
        services.AddTransient<IQueryStringReader, QueryStringReader>();
        services.AddHttpClient(HttpClientNames.Default)
            .ConfigureHttpClient((provider, client) => AddUserAgent(client.DefaultRequestHeaders.UserAgent, provider));
        return services;
    }

    /// <summary>
    /// Adds <see cref="IAppDataPaths" />, rooted at <paramref name="rootOverride" /> (<c>--app-data</c>) when set.
    /// Needs an <see cref="IAppDataLocation" /> from QMM.Platform.
    /// </summary>
    public static IServiceCollection AddQmmAppData(this IServiceCollection services, string? rootOverride)
    {
        services.AddSingleton(new AppDataOptions(rootOverride));
        // Singleton: the root is resolved once and shared, like settings.
        services.AddSingleton<IAppDataPaths, AppDataPaths>();
        return services;
    }

    private static void AddUserAgent(HttpHeaderValueCollection<ProductInfoHeaderValue> header, IServiceProvider provider)
    {
        foreach (var value in provider.GetRequiredService<IUserAgent>().Values)
        {
            header.Add(value);
        }
    }
}