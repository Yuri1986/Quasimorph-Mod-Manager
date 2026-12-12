using Microsoft.Extensions.DependencyInjection;

using QMM.App.ModBackups.Abstractions;
using QMM.App.ModBackups.Services;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the UI half of mod backups (issue #138): the workflow behind the details panel's Back up, the rows'
/// context menu and More → Back up all mods.
/// </summary>
public static class AppBackupServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IModBackupWorkflow" />. Needs <c>AddQmmBackup</c> (through <c>AddQmmImport</c>),
    /// <c>AddQmmDialogs</c> and <c>AddQmmLibraryView</c> (for the mods' titles).
    /// </summary>
    public static IServiceCollection AddQmmAppBackup(this IServiceCollection services)
    {
        services.AddTransient<IModBackupWorkflow, ModBackupWorkflow>();
        return services;
    }
}