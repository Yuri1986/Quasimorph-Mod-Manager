using Microsoft.Extensions.DependencyInjection;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;
using QMM.Core.SteamCmd.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the SteamCMD bootstrapper and client (F11). Needs <c>AddQmmCore()</c> for the named HTTP client and
/// <c>AddQmmSteamCmdPlatform()</c> from QMM.Platform.
/// </summary>
public static class SteamCmdServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="ISteamCmdBootstrapper" />, <see cref="ISteamCmdHealthChecker" />, <see cref="ISteamCmdClient" />
    /// and their parts with the production
    /// <see cref="SteamCmdOptions" />.
    /// </summary>
    public static IServiceCollection AddQmmSteamCmd(this IServiceCollection services)
    {
        services.AddSingleton(new SteamCmdOptions());
        // Transient: none of them holds state or a disposable; the downloader creates an HttpClient per call.
        services.AddTransient<ISteamCmdOutputParser, SteamCmdOutputParser>();
        services.AddTransient<ISteamCmdMissingLibraryDetector, SteamCmdMissingLibraryDetector>();
        services.AddTransient<ISteamCmdProcess, SteamCmdProcess>();
        services.AddTransient<ISteamCmdArchiveDownloader, SteamCmdArchiveDownloader>();
        services.AddTransient<ISteamCmdArchiveReader, SteamCmdArchiveReader>();
        services.AddTransient<ISteamCmdArchiveVerifier, SteamCmdArchiveVerifier>();
        services.AddTransient<ISteamCmdArchiveExtractor, SteamCmdArchiveExtractor>();
        services.AddTransient<ISteamCmdSelfUpdater, SteamCmdSelfUpdater>();
        services.AddTransient<ISteamCmdBootstrapper, SteamCmdBootstrapper>();
        services.AddTransient<ISteamCmdHealthChecker, SteamCmdHealthChecker>();
        services.AddTransient<ISteamCmdDownloadFolderProbe, SteamCmdDownloadFolderProbe>();
        // Transient: it creates a new reporter per download, which the client keeps for that download only.
        services.AddTransient<ISteamCmdRunReporterFactory, SteamCmdRunReporterFactory>();
        services.AddTransient<ISteamCmdClient, SteamCmdClient>();
        return services;
    }
}