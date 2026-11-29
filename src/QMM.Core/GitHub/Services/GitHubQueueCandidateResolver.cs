using Microsoft.Extensions.Logging;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubQueueCandidateResolver" /> on <see cref="IGitHubReleaseClient" />,
/// <see cref="IGitHubAssetSelector" /> and <see cref="IGitHubChoices" />. New entries never include pre-releases
/// (the per-mod option starts off).
/// </summary>
public sealed class GitHubQueueCandidateResolver(
    IGitHubReleaseClient client,
    IGitHubAssetSelector selector,
    IGitHubChoices choices,
    IClock clock,
    ILogger<GitHubQueueCandidateResolver> logger) : IGitHubQueueCandidateResolver
{
    /// <summary>
    /// The asset name shown for the repository's source archive.
    /// </summary>
    public const string ZipballAssetName = "Source code";

    /// <summary>
    /// The reason given when the user cancelled the choice among several archives.
    /// </summary>
    public const string NoAssetChosenReason = "No release file was chosen.";

    /// <summary>
    /// The reason given when the release has no archive and the user declined the source archive.
    /// </summary>
    public const string NoArchiveReason = "Its release has no .zip, .tar.gz or .tgz file.";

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

            var (entry, reason) = await ResolveOneAsync(reference, cancellationToken);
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
        var lookup = await client.GetReleaseAsync(reference.Owner, reference.Repository, reference.Tag, includePrerelease: false, cancellationToken);
        if (!lookup.IsSuccess)
        {
            return (null, lookup.Error.Message);
        }

        var release = lookup.Release;
        var selection = selector.Select(release, null);
        GitHubDownloadTarget? target;
        string assetName;
        if (selection.Asset is { } asset)
        {
            target = selector.ForAsset(asset);
            assetName = asset.Name;
        }
        else if (selection.Candidates.Count > 1)
        {
            var chosen = await choices.ChooseAssetAsync(name, release, selection.Candidates);
            if (chosen is null)
            {
                return (null, NoAssetChosenReason);
            }

            target = selector.ForAsset(chosen);
            assetName = chosen.Name;
        }
        else if (release.ZipballUrl is not null && await choices.ConfirmZipballAsync(name, release))
        {
            target = selector.ForZipball(reference.Repository, release);
            assetName = ZipballAssetName;
        }
        else
        {
            return (null, NoArchiveReason);
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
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
        return (new QueueEntry(source, reference.Repository, release.PublishedAt, clock.UtcNow, AssetName: assetName), null);
    }
}
