using Microsoft.Extensions.DependencyInjection;

using QMM.App.Installation.Abstractions;
using QMM.App.Installation.Services;
using QMM.App.Removal.Abstractions;
using QMM.App.Removal.Services;
using QMM.Core.Installation.Abstractions;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the install pipeline's UI half (F10): the duplicate dialog, the startup clean-up and the Remove workflow.
/// </summary>
public static class AppInstallationServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IDuplicateResolver" />, <see cref="IStartupInstallCleanup" /> and
    /// <see cref="IModRemovalWorkflow" />. Needs <c>AddQmmInstallation</c>, <c>AddQmmDialogs</c> and
    /// <c>AddQmmOperationGuard</c>.
    /// </summary>
    public static IServiceCollection AddQmmAppInstallation(this IServiceCollection services)
    {
        services.AddTransient<IDuplicateResolver, DialogDuplicateResolver>();
        services.AddTransient<IStartupInstallCleanup, StartupInstallCleanup>();
        services.AddTransient<IModRemovalWorkflow, ModRemovalWorkflow>();
        return services;
    }
}