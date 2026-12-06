using Microsoft.Extensions.Logging;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubQueueCandidateResolver" /> on <see cref="IGitHubReleaseClient" /> and
/// <see cref="IGitHubTargetChooser" />. New entries never include pre-releases
/// (the per-mod option starts off).
/// </summary>
public sealed class GitHubQueueCandidateResolver : IGitHubQueueCandidateResolver
{
    /// <summary>
    /// The asset name shown for the repository's source archive.
    /// </summary>
    public const string ZipballAssetName = GitHubTargetChooser.ZipballDisplayName;

    /// <summary>
    /// The reason given when the user cancelled the choice among several archives.
    /// </summary>
    public const string NoAssetChosenReason = "No release file was chosen.";

    /// <summary>
    /// The reason given when the release has no archive and the user declined the source archive.
    /// </summary>
    public const string NoArchiveReason = "Its release has no .zip, .tar.gz or .tgz file.";

    private readonly IGitHubReleaseClient _client;
    private readonly IGitHubTargetChooser _chooser;
    private readonly IClock _clock;
    private readonly ILogger<GitHubQueueCandidateResolver> _logger;

    public GitHubQueueCandidateResolver(
        IGitHubReleaseClient client,
        IGitHubTargetChooser chooser,
        IClock clock,
        ILogger<GitHubQueueCandidateResolver> logger)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(chooser);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(logger);
        _client = client;
        _chooser = chooser;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<GitHubQueueCandidates> ResolveAsync(IReadOnlyList<ClassifiedInput> inputs, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        var entries = new List<QueueEntry>();
        var rejected = new List<RejectedInput>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var input in inputs)
        {
            if (input.GitHub is not { } reference || !seen.Add($"{reference.Owner}/{reference.Repository}"))
            {
                continue;
            }

            var (entry, reason) = await ResolveOneAsync(reference, cancellationToken).ConfigureAwait(false);
            if (entry is not null)
            {
                entries.Add(entry);
            }
            else
            {
                rejected.Add(new RejectedInput(input.Text, reason!));
            }
        }

        return new GitHubQueueCandidates(entries, rejected);
    }

    private async Task<(QueueEntry? Entry, string? Reason)> ResolveOneAsync(GitHubRepositoryReference reference, CancellationToken cancellationToken)
    {
        var name = $"{reference.Owner}/{reference.Repository}";
        var lookup = await _client.GetReleaseAsync(reference.Owner, reference.Repository, reference.Tag, includePrerelease: false, cancellationToken).ConfigureAwait(false);
        if (!lookup.IsSuccess)
        {
            return (null, lookup.Error.Message);
        }

        var release = lookup.Release;
        var choice = await _chooser.ChooseAsync(name, reference.Repository, release, assetPattern: null).ConfigureAwait(false);
        if (!choice.IsChosen)
        {
            return (null, choice.Status == GitHubTargetChoiceStatus.NoAssetChosen ? NoAssetChosenReason : NoArchiveReason);
        }

        var target = choice.Target;
        var assetName = choice.DisplayName;

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Resolved {Repository} to release {Tag}, file {AssetName} (pattern {AssetPattern})",
                name,
                release.TagName,
                assetName,
                target.AssetPattern);
        }

        var source = new GitHubModSource(
            reference.Owner,
            reference.Repository,
            target.AssetPattern,
            release.TagName,
            release.PublishedAt,
            IncludePrerelease: false,
            Pinned: reference.Tag is not null);
        return (new QueueEntry(source, reference.Repository, release.PublishedAt, _clock.UtcNow, AssetName: assetName), null);
    }
}