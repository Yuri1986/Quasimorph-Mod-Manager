using Microsoft.Extensions.DependencyInjection;

using QMM.Core.LoadFailures.Abstractions;
using QMM.Core.LoadFailures.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers reading the <c>Player.log</c> load failures (F15). Needs <c>AddQmmSettings()</c> and an
/// <c>IFileSystem</c>.
/// </summary>
public static class LoadFailuresServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IPlayerLogParser" /> and <see cref="IPlayerLogReader" />.
    /// </summary>
    public static IServiceCollection AddQmmLoadFailures(this IServiceCollection services)
    {
        services.AddTransient<IPlayerLogParser, PlayerLogParser>();
        services.AddTransient<IPlayerLogReader, PlayerLogReader>();
        return services;
    }
}