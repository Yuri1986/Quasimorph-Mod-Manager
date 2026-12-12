using System.Diagnostics.CodeAnalysis;

using Microsoft.Extensions.Logging;

using QMM.Core.Archives.Models;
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
    /// The reason given when the user cancelled the choice among several archives.
    /// </summary>
    public const string NoAssetChosenReason = "No release file was chosen.";

    /// <summary>
    /// The reason given when the release has no archive and the user declined the source archive.
    /// </summary>
    public static readonly string NoArchiveReason = $"Its release has no {ArchiveFormats.ExtensionsText} file.";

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
            if (input.GitHub is not { } reference || !seen.Add(reference.FullName))
            {
                continue;
            }

            var resolution = await ResolveOneAsync(reference, cancellationToken).ConfigureAwait(false);
            if (resolution.IsResolved)
            {
                entries.Add(resolution.Entry);
            }
            else
            {
                rejected.Add(new RejectedInput(input.Text, resolution.Reason));
            }
        }

        return new GitHubQueueCandidates(entries, rejected);
    }

    private async Task<Resolution> ResolveOneAsync(GitHubRepositoryReference reference, CancellationToken cancellationToken)
    {
        var name = reference.FullName;
        var lookup = await _client.GetReleaseAsync(reference.Owner, reference.Repository, reference.Tag, GitHubReleaseChannel.Stable, cancellationToken).ConfigureAwait(false);
        if (!lookup.IsSuccess)
        {
            return new Resolution(null, lookup.Error.Message);
        }

        var release = lookup.Release;
        var choice = await _chooser.ChooseAsync(name, reference.Repository, release, remembered: null).ConfigureAwait(false);
        if (!choice.IsChosen)
        {
            return new Resolution(null, choice.Status == GitHubTargetChoiceStatus.NoAssetChosen ? NoAssetChosenReason : NoArchiveReason);
        }

        var target = choice.Target;
        var assetName = choice.DisplayName;
        var assetPattern = target.AssetChoice.ToString();

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Resolved {Repository} to release {Tag}, file {AssetName} (pattern {AssetPattern})",
                name,
                release.TagName,
                assetName,
                assetPattern);
        }

        var source = new GitHubModSource(
            reference.Owner,
            reference.Repository,
            assetPattern,
            release.TagName,
            release.PublishedAt,
            IncludePrerelease: false,
            Pinned: reference.Tag is not null);
        return new Resolution(new QueueEntry(source, reference.Repository, release.PublishedAt, _clock.UtcNow, AssetName: assetName), null);
    }

    /// <summary>
    /// One repository's queue entry, or why it has none: exactly one of the two is set.
    /// </summary>
    private sealed record Resolution(QueueEntry? Entry, string? Reason)
    {
        [MemberNotNullWhen(true, nameof(Entry))]
        [MemberNotNullWhen(false, nameof(Reason))]
        public bool IsResolved => Entry is not null;
    }
}