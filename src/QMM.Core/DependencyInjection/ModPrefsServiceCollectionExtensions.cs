using Microsoft.Extensions.DependencyInjection;

using QMM.Core.ModPrefs.Abstractions;
using QMM.Core.ModPrefs.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the <c>modprefs.json</c> store (F10). Needs <c>AddQmmCore()</c>, <c>AddQmmSettings()</c> and an
/// <c>IFileSystem</c>.
/// </summary>
public static class ModPrefsServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IModPrefsStore" />.
    /// </summary>
    public static IServiceCollection AddQmmModPrefs(this IServiceCollection services)
    {
        // Singleton: it owns the lock that serializes modprefs.json writes (a disposable).
        services.AddSingleton<IModPrefsStore, ModPrefsStore>();
        return services;
    }
}