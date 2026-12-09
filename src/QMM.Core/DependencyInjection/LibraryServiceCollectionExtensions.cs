using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the library core (F09): manifest parser and reader, source detection, state store, scanner, sanitizer and problem
/// detector; and the library loader and status resolver (F14). Needs <c>AddQmmCore()</c>, <c>AddQmmAppData()</c>,
/// <c>AddQmmSettings()</c>, <c>AddQmmModUpdates()</c> (for the status resolver), <c>AddQmmModPrefs()</c> and an
/// <c>IFileSystem</c>.
/// </summary>
public static class LibraryServiceCollectionExtensions
{
    /// <summary>
    /// Adds the library core services.
    /// </summary>
    public static IServiceCollection AddQmmLibrary(this IServiceCollection services)
    {
        services.AddTransient<IModManifestParser, ModManifestParser>();
        services.AddTransient<IModManifestReader, ModManifestReader>();
        services.AddTransient<IModPageLinks, ModPageLinks>();
        services.AddTransient<IModSourceDetector, ModSourceDetector>();
        services.AddTransient<IFolderNameSanitizer, FolderNameSanitizer>();
        services.AddTransient<IModProblemDetector, ModProblemDetector>();
        services.AddTransient<IModScanner, ModScanner>();
        services.AddTransient<IModStatusResolver, ModStatusResolver>();
        services.AddTransient<IModPinning, ModPinning>();
        services.AddTransient<ILibraryLoader, LibraryLoader>();
        // Singleton: it owns the lock that serializes state.json updates (a disposable).
        services.AddSingleton<IModStateStore, ModStateStore>();
        return services;
    }
}