using Microsoft.Extensions.DependencyInjection;

using QMM.Core.SelfUpdate.Abstractions;
using QMM.Core.SelfUpdate.Services;
using QMM.Core.Versioning.Abstractions;
using QMM.Core.Versioning.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the parts of QMM's self-update (F22) that don't depend on Velopack. Needs <c>AddQmmCore()</c>,
/// <c>AddQmmSystemIntegration()</c> and <c>AddQmmGitHub()</c>. The app picks the <c>ISelfUpdateService</c> by install
/// kind (<c>AddQmmAppSelfUpdate</c>).
/// </summary>
public static class SelfUpdateServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="ISemanticVersionComparer" />, <see cref="IUpdateChannelPolicy" /> and <see cref="NotifyOnlySelfUpdateService" /> (as itself).
    /// </summary>
    public static IServiceCollection AddQmmSelfUpdate(this IServiceCollection services)
    {
        services.AddTransient<ISemanticVersionComparer, SemanticVersionComparer>();
        services.AddTransient<IUpdateChannelPolicy, UpdateChannelPolicy>();
        services.AddTransient<NotifyOnlySelfUpdateService>();
        return services;
    }
}