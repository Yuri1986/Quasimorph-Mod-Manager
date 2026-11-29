using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Services;

namespace QMM.Core;

/// <summary>
/// Registers the library core (F09): manifest parser, source detection, state store, scanner, sanitizer and problem
/// detector. Needs <c>AddQmmCore()</c>, <c>AddQmmAppData()</c> and an <c>IFileSystem</c>.
/// </summary>
public static class LibraryServiceCollectionExtensions
{
    /// <summary>
    /// Adds the library core services.
    /// </summary>
    public static IServiceCollection AddQmmLibrary(this IServiceCollection services)
    {
        services.AddTransient<IModManifestParser, ModManifestParser>();
        services.AddTransient<IModSourceDetector, ModSourceDetector>();
        services.AddTransient<IFolderNameSanitizer, FolderNameSanitizer>();
        services.AddTransient<IModProblemDetector, ModProblemDetector>();
        services.AddTransient<IModScanner, ModScanner>();
        // Singleton: it owns the lock that serializes state.json updates (a disposable).
        services.AddSingleton<IModStateStore, ModStateStore>();
        return services;
    }
}