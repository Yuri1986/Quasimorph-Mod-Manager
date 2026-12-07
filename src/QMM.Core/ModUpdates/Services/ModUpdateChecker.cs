using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.ModUpdates.Services;

/// <summary>
/// <see cref="IModUpdateChecker" /> on <see cref="IWorkshopApiClient" />, <see cref="IGitHubReleaseClient" /> and
/// <see cref="IModVersionComparer" />. A rate limit can be waited out through <see cref="IGitHubRateLimitPrompt" />.
/// </summary>
public sealed class ModUpdateChecker : IModUpdateChecker
{
    /// <summary>
    /// The Workshop change notes page of an item; <c>{0}</c> is the Workshop ID.
    /// </summary>
    public const string WorkshopChangeNotesFormat = "https://steamcommunity.com/sharedfiles/filedetails/changelog/{0}";

    private readonly IWorkshopApiClient _workshop;
    private readonly IGitHubReleaseClient _gitHub;
    private readonly IModVersionComparer _comparer;
    private readonly IGitHubRateLimitPrompt _rateLimitPrompt;
    private readonly ILogger<ModUpdateChecker> _logger;

    public ModUpdateChecker(
        IWorkshopApiClient workshop,
        IGitHubReleaseClient gitHub,
        IModVersionComparer comparer,
        IGitHubRateLimitPrompt rateLimitPrompt,
        ILogger<ModUpdateChecker> logger)
    {
        ArgumentNullException.ThrowIfNull(workshop);
        ArgumentNullException.ThrowIfNull(gitHub);
        ArgumentNullException.ThrowIfNull(comparer);
        ArgumentNullException.ThrowIfNull(rateLimitPrompt);
        ArgumentNullException.ThrowIfNull(logger);
        _workshop = workshop;
        _gitHub = gitHub;
        _comparer = comparer;
        _rateLimitPrompt = rateLimitPrompt;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModUpdateCheckResult> CheckAsync(
        IReadOnlyList<InstalledMod> mods,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);

        var versions = new Dictionary<string, RemoteModVersion>(StringComparer.OrdinalIgnoreCase);
        var titles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();
        await CheckWorkshopAsync(mods, versions, titles, errors, cancellationToken).ConfigureAwait(false);
        await CheckGitHubAsync(mods, versions, errors, cancellationToken).ConfigureAwait(false);

        var updates = mods
            .Where(mod => versions.TryGetValue(mod.Folder, out var remote) && _comparer.IsOutdated(mod, remote))
            .Select(mod => new ModUpdateCandidate(mod, TitleOf(mod, titles), versions[mod.Folder]))
            .ToList();
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Checked {CheckedCount} mods for updates: {UpdateCount} outdated, {ErrorCount} sources couldn't be asked",
                versions.Count,
                updates.Count,
                errors.Count);
        }

        return new ModUpdateCheckResult(updates, versions, errors);
    }

    private async Task CheckWorkshopAsync(
        IReadOnlyList<InstalledMod> mods,
        Dictionary<string, RemoteModVersion> versions,
        Dictionary<string, string> titles,
        List<string> errors,
        CancellationToken cancellationToken)
    {
        // Every Workshop mod is asked for, so a ban shows on all of them. An unknown baseline is never compared (it
        // would list every pre-existing mod), so only a ban is recorded for it.
        var checkable = mods.Where(mod => mod.Source is WorkshopModSource).ToList();
        if (checkable.Count == 0)
        {
            return;
        }

        var result = await _workshop.GetDetailsAsync(
            checkable.Select(mod => ((WorkshopModSource)mod.Source).WorkshopId),
            cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            _logger.LogWarning("Couldn't check Workshop mods for updates: {Error}", result.Error.Message);
            errors.Add(result.Error.Message);
            return;
        }

        var lookups = result.Value.ToDictionary(lookup => lookup.Id);
        foreach (var mod in checkable)
        {
            var id = ((WorkshopModSource)mod.Source).WorkshopId;
            var lookup = lookups.GetValueOrDefault(id);
            if (lookup is { Status: WorkshopItemStatus.Banned })
            {
                versions[mod.Folder] = new RemoteModVersion(
                    RemoteModVersionKind.Banned,
                    lookup.Details?.TimeUpdated,
                    BanReason: lookup.BanReason);
                if (lookup.Details is { } bannedDetails)
                {
                    titles[mod.Folder] = bannedDetails.Title;
                }
            }
            else if (mod.State?.TimeUpdated is null)
            {
                continue;
            }
            else if (lookup is { Status: WorkshopItemStatus.Ok, Details: { } details })
            {
                versions[mod.Folder] = new RemoteModVersion(
                    RemoteModVersionKind.Available,
                    details.TimeUpdated,
                    ChangeNotesUrl: new Uri(string.Format(CultureInfo.InvariantCulture, WorkshopChangeNotesFormat, id)));
                titles[mod.Folder] = details.Title;
            }
            else
            {
                versions[mod.Folder] = RemoteModVersion.RemovedFromWorkshop;
            }
        }
    }

    private async Task CheckGitHubAsync(
        IReadOnlyList<InstalledMod> mods,
        Dictionary<string, RemoteModVersion> versions,
        List<string> errors,
        CancellationToken cancellationToken)
    {
        // A mod pack's mods share one repository, so each repository is asked once.
        var repositories = mods
            .Where(mod => mod.Source is GitHubModSource { Pinned: false })
            .GroupBy(mod => RepositoryKey((GitHubModSource)mod.Source), StringComparer.OrdinalIgnoreCase);
        foreach (var repository in repositories)
        {
            var source = (GitHubModSource)repository.First().Source;
            var name = $"{source.Owner}/{source.Repo}";
            Task<GitHubReleaseLookup> LookUpAsync() =>
                _gitHub.GetReleaseAsync(source.Owner, source.Repo, null, source.IncludePrerelease, cancellationToken);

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
                errors.Add($"{name}: {lookup.Error.Message}");
                if (lookup.Error.Kind == GitHubApiErrorKind.RateLimited)
                {
                    // Every further request would be refused too, until the limit resets.
                    return;
                }

                continue;
            }

            foreach (var mod in repository)
            {
                versions[mod.Folder] = version;
            }
        }
    }

    private static string RepositoryKey(GitHubModSource source) =>
        string.Create(CultureInfo.InvariantCulture, $"{source.Owner}/{source.Repo}/{source.IncludePrerelease}");

    private static string TitleOf(InstalledMod mod, Dictionary<string, string> titles) =>
        !string.IsNullOrWhiteSpace(mod.State?.Title)
            ? mod.State.Title
            : titles.TryGetValue(mod.Folder, out var title) && !string.IsNullOrWhiteSpace(title)
            ? title
            : mod.UniqueModName ?? mod.Folder;
}