using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using QMM.Core.ModBackups.Abstractions;
using QMM.Core.ModBackups.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers mod backups (issue #138): writing them, naming them, and reading a backup's metadata when it is imported.
/// Needs <c>AddQmmCore()</c> (also for the <c>IGitHubUrls</c>), <c>AddQmmAppData()</c>, <c>AddQmmLibrary()</c>, <c>AddQmmWorkshop()</c> (the Workshop
/// source factory) and an <c>IFileSystem</c>.
/// </summary>
public static class BackupServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IModBackupWriter" />, <see cref="IModBackupFileNamer" /> and <see cref="IModBackupReader" /> with one
    /// <see cref="IModSourceRestorer" /> per source kind it restores.
    /// </summary>
    public static IServiceCollection AddQmmBackup(this IServiceCollection services)
    {
        services.TryAddTransient<IModBackupWriter, ModBackupWriter>();
        services.TryAddTransient<IModBackupFileNamer, ModBackupFileNamer>();
        // One restorer per source kind a backup can restore.
        services.TryAddEnumerable(ServiceDescriptor.Transient<IModSourceRestorer, WorkshopSourceRestorer>());
        services.TryAddEnumerable(ServiceDescriptor.Transient<IModSourceRestorer, GitHubSourceRestorer>());
        services.TryAddTransient<IModBackupReader, ModBackupReader>();
        return services;
    }
}