using Microsoft.Extensions.DependencyInjection;

using QMM.App.SelfRemoval.Abstractions;
using QMM.App.SelfRemoval.Services;
using QMM.App.SelfRemoval.ViewModels;
using QMM.App.SelfRemoval.Views;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers More → "Remove QMM from this computer…" (ADR 0014).
/// </summary>
public static class AppSelfRemovalServiceCollectionExtensions
{
    /// <summary>
    /// Adds the removal workflow and its dialog.
    /// </summary>
    public static IServiceCollection AddQmmAppSelfRemoval(this IServiceCollection services)
    {
        services.AddTransient<IQmmRemovalWorkflow, QmmRemovalWorkflow>();
        services.AddQmmView<RemoveQmmDialogViewModel, RemoveQmmDialogView>();
        return services;
    }
}