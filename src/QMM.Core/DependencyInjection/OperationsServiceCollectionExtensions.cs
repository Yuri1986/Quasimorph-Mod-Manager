using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the OS-independent half of the operation guard (F07): the requirements catalogue, the preflight check and
/// the operation-in-progress tracker. The guard itself, which shows dialogs, comes from QMM.App's
/// <c>AddQmmOperationGuard()</c>.
/// </summary>
public static class OperationsServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IOperationRequirementsCatalogue" />, <see cref="IOperationPreflight" /> and
    /// <see cref="IOperationTracker" />. Needs <c>AddQmmSettings</c> and an <c>IGameProcessDetector</c>.
    /// </summary>
    public static IServiceCollection AddQmmOperations(this IServiceCollection services)
    {
        services.AddTransient<IOperationRequirementsCatalogue, OperationRequirementsCatalogue>();
        services.AddTransient<IOperationPreflight, OperationPreflight>();
        // Singleton: shared state (the running operations).
        services.AddSingleton<IOperationTracker, OperationTracker>();
        return services;
    }
}