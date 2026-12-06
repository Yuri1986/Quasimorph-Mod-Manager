using Microsoft.Extensions.DependencyInjection;

using QMM.Core.GitHub.Models;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the test-only GitHub API address from <c>--github-api</c>.
/// </summary>
public static class GitHubTestApiServiceCollectionExtensions
{
    /// <summary>
    /// With <paramref name="gitHubApi" />, registers <see cref="GitHubApiOptions" /> pointing there, before
    /// <c>AddQmmGitHub</c> would add GitHub's own address; without it, changes nothing.
    /// </summary>
    public static IServiceCollection AddQmmGitHubTestApi(this IServiceCollection services, Uri? gitHubApi)
    {
        if (gitHubApi is not null)
        {
            services.AddSingleton(new GitHubApiOptions { BaseAddress = gitHubApi });
        }

        return services;
    }
}