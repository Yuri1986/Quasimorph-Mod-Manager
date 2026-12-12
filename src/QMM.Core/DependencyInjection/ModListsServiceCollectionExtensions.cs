using Microsoft.Extensions.DependencyInjection;

using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the named mod lists: their store in <c>&lt;AppData&gt;</c>, export and import. Needs
/// <c>AddQmmCore()</c> (the JSON store, the file system and the <c>&lt;AppData&gt;</c> paths) and <c>AddQmmGitHub()</c>
/// (the <c>IGitHubUrls</c> that checks an imported list's repositories).
/// </summary>
public static class ModListsServiceCollectionExtensions
{
    /// <summary>
    /// Adds the mod-list services.
    /// </summary>
    public static IServiceCollection AddQmmModLists(this IServiceCollection services)
    {
        services.AddTransient<IModListStore, ModListStore>();
        services.AddTransient<IModListFiles, ModListFiles>();
        services.AddTransient<IModListComposer, ModListComposer>();
        return services;
    }
}