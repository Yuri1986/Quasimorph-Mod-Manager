using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using QMM.Core.Archives.Abstractions;
using QMM.Core.Archives.Models;
using QMM.Core.Archives.Services;
using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the safe archive extractor and the archive and folder import (F16). Needs <c>AddQmmCore()</c>,
/// <c>AddQmmAppData()</c>, <c>AddQmmLibrary()</c>, <c>AddQmmGitHub()</c> (for reading backups) and an
/// <c>IFileSystem</c>.
/// </summary>
public static class ImportServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IArchiveExtractor" /> with the spec's caps (<see cref="ArchiveLimits.Default" />, unless an
    /// <see cref="ArchiveLimits" /> instance is already registered).
    /// </summary>
    public static IServiceCollection AddQmmArchives(this IServiceCollection services)
    {
        services.TryAddSingleton(ArchiveLimits.Default);
        services.TryAddTransient<IArchiveEntryPathResolver, ArchiveEntryPathResolver>();
        services.TryAddTransient<IArchiveExtractor, ArchiveExtractor>();
        return services;
    }

    /// <summary>
    /// Adds the archive extractor, the staging area, mod-root discovery, the import preparer and the archive mod
    /// source factory, and the mod backups whose metadata an import reads (<c>AddQmmBackup</c>).
    /// </summary>
    public static IServiceCollection AddQmmImport(this IServiceCollection services)
    {
        services.AddQmmArchives();
        services.AddQmmBackup();
        services.AddTransient<IStagingArea, StagingArea>();
        services.AddTransient<IModRootFinder, ModRootFinder>();
        services.AddTransient<IImportPreparer, ImportPreparer>();
        return services;
    }
}