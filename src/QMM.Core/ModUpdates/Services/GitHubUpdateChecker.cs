using Microsoft.Extensions.Logging;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Services;

/// <summary>
/// <see cref="IModSourceUpdateChecker" /> for GitHub mods that aren't pinned: one <see cref="IGitHubReleaseClient" />
/// request per repository and pre-release choice. A rate limit can be waited out through
/// <see cref="IGitHubRateLimitPrompt" />; otherwise it ends the GitHub part of the check.
/// </summary>
public sealed class GitHubUpdateChecker : IModSourceUpdateChecker
{
    private readonly IGitHubReleaseClient _gitHub;
    private readonly IGitHubRateLimitPrompt _rateLimitPrompt;
    private readonly ILogger<GitHubUpdateChecker> _logger;

    public GitHubUpdateChecker(IGitHubReleaseClient gitHub, IGitHubRateLimitPrompt rateLimitPrompt, ILogger<GitHubUpdateChecker> logger)
    {
        ArgumentNullException.ThrowIfNull(gitHub);
        ArgumentNullException.ThrowIfNull(rateLimitPrompt);
        ArgumentNullException.ThrowIfNull(logger);
        _gitHub = gitHub;
        _rateLimitPrompt = rateLimitPrompt;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task CheckAsync(IReadOnlyList<InstalledMod> mods, ModUpdateCheckState state, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(state);

        // A mod pack's mods share one repository, so each repository is asked once.
        var repositories = mods
            .Where(mod => mod.Source is GitHubModSource { Pinned: false })
            .GroupBy(mod => ((GitHubModSource)mod.Source).ReleaseKey, GitHubModSource.KeyComparer);
        foreach (var repository in repositories)
        {
            var source = (GitHubModSource)repository.First().Source;
            var name = source.FullName;
            Task<GitHubReleaseLookup> LookUpAsync() =>
                _gitHub.GetReleaseAsync(source.Owner, source.Repo, null, source.ReleaseChannel, cancellationToken);

            var lookup = await LookUpAsync().ConfigureAwait(false);
            while (lookup is { IsSuccess: false, Error: { Kind: GitHubApiErrorKind.RateLimited, ResetAt: { } resetAt } }
                && await _rateLimitPrompt.WaitForResetAsync(resetAt, cancellationToken).ConfigureAwait(false))
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Waited for the GitHub rate limit to reset; checking {Repository} again", name);
                }

                lookup = await LookUpAsync().ConfigureAwait(false);
            }

            RemoteModVersion version;
            if (lookup.IsSuccess)
            {
                version = new RemoteModVersion(
                    RemoteModVersionKind.Available,
                    lookup.Release.PublishedAt,
                    lookup.Release.TagName,
                    lookup.Release.HtmlUrl);
            }
            else if (lookup.Error.Kind == GitHubApiErrorKind.NotFound)
            {
                version = RemoteModVersion.ReleaseMissing;
            }
            else
            {
                _logger.LogWarning("Couldn't check {Repository} for updates: {Error}", name, lookup.Error.Message);
                state.Fail($"{name}: {lookup.Error.Message}");
                if (lookup.Error.Kind == GitHubApiErrorKind.RateLimited)
                {
                    // Every further request would be refused too, until the limit resets.
                    return;
                }

                continue;
            }

            foreach (var mod in repository)
            {
                state.Answer(mod.Folder, version);
            }
        }
    }
}