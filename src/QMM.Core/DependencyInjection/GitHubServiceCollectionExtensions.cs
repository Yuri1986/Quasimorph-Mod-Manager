using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Settings.Abstractions;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the GitHub source (F17). Needs <c>AddQmmCore()</c>, <c>AddQmmAppData()</c>, <c>AddQmmSettings()</c>,
/// <c>AddQmmImport()</c>, <c>AddQmmInstallation()</c>, <c>AddQmmQueue()</c>, an <c>ISecretStore</c> (QMM.Platform)
/// and an <see cref="IGitHubChoices" /> (QMM.App).
/// </summary>
public static class GitHubServiceCollectionExtensions
{
    /// <summary>
    /// Adds the release client and its answer cache, the asset selector, the downloader, the token store (also
    /// as the <see cref="IGitHubTokenStatus" /> the startup log reads), the queue candidate resolver, the
    /// release installer, the queue runner and the pinning of installed GitHub mods.
    /// </summary>
    public static IServiceCollection AddQmmGitHub(this IServiceCollection services)
    {
        services.TryAddSingleton(new GitHubApiOptions());
        services.AddTransient<IGitHubTokenStore, GitHubTokenStore>();
        services.AddTransient<IGitHubTokenStatus, GitHubTokenStore>();
        // Singleton: it holds the cached answers and the lock that serializes github-cache.json writes (a disposable).
        services.AddSingleton<IGitHubResponseCache, GitHubResponseCache>();
        // Singleton: an API client (CLAUDE.md); its IHttpRequestTimeout creates a factory client per request.
        services.AddSingleton<IGitHubReleaseClient, GitHubReleaseClient>();
        services.AddTransient<IGitHubAssetSelector, GitHubAssetSelector>();
        services.AddTransient<IGitHubDownloader, GitHubDownloader>();
        services.AddTransient<IGitHubTargetChooser, GitHubTargetChooser>();
        services.AddTransient<IGitHubUrls, GitHubUrls>();
        services.AddTransient<IGitHubQueueCandidateResolver, GitHubQueueCandidateResolver>();
        services.AddTransient<IGitHubReleasePackageFetcher, GitHubReleasePackageFetcher>();
        services.AddTransient<IGitHubDownloadProgressFactory, GitHubDownloadProgressFactory>();
        services.AddTransient<IGitHubInstallPlanner, GitHubInstallPlanner>();
        services.AddTransient<IGitHubReleaseInstaller, GitHubReleaseInstaller>();
        services.AddTransient<IGitHubQueueRunner, GitHubQueueRunner>();
        return services;
    }
}