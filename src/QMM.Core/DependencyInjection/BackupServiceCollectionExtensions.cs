using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using QMM.Core.ModBackups.Abstractions;
using QMM.Core.ModBackups.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers mod backups (issue #138): writing them, naming them, and reading a backup's metadata when it is imported.
/// Needs <c>AddQmmCore()</c>, <c>AddQmmAppData()</c>, <c>AddQmmLibrary()</c>, <c>AddQmmGitHub()</c> (the
/// <c>IGitHubUrls</c>) and an <c>IFileSystem</c>.
/// </summary>
public static class BackupServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IModBackupWriter" />, <see cref="IModBackupFileNamer" /> and <see cref="IModBackupReader" />.
    /// </summary>
    public static IServiceCollection AddQmmBackup(this IServiceCollection services)
    {
        services.TryAddTransient<IModBackupWriter, ModBackupWriter>();
        services.TryAddTransient<IModBackupFileNamer, ModBackupFileNamer>();
        services.TryAddTransient<IModBackupReader, ModBackupReader>();
        return services;
    }
}