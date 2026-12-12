using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.ModUpdates.Services;

/// <summary>
/// <see cref="IModUpdateChecker" /> on <see cref="IWorkshopApiClient" />, <see cref="IGitHubReleaseClient" /> and
/// <see cref="IModVersionComparer" />. A rate limit can be waited out through <see cref="IGitHubRateLimitPrompt" />.
/// </summary>
public sealed class ModUpdateChecker : IModUpdateChecker
{
    private readonly IWorkshopApiClient _workshop;
    private readonly IGitHubReleaseClient _gitHub;
    private readonly IModVersionComparer _comparer;
    private readonly IGitHubRateLimitPrompt _rateLimitPrompt;
    private readonly IWorkshopAddresses _addresses;
    private readonly IAppDataLocation _location;
    private readonly ILogger<ModUpdateChecker> _logger;

    public ModUpdateChecker(
        IWorkshopApiClient workshop,
        IGitHubReleaseClient gitHub,
        IModVersionComparer comparer,
        IGitHubRateLimitPrompt rateLimitPrompt,
        IWorkshopAddresses addresses,
        IAppDataLocation location,
        ILogger<ModUpdateChecker> logger)
    {
        ArgumentNullException.ThrowIfNull(workshop);
        ArgumentNullException.ThrowIfNull(gitHub);
        ArgumentNullException.ThrowIfNull(comparer);
        ArgumentNullException.ThrowIfNull(rateLimitPrompt);
        ArgumentNullException.ThrowIfNull(addresses);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(logger);
        _workshop = workshop;
        _gitHub = gitHub;
        _comparer = comparer;
        _rateLimitPrompt = rateLimitPrompt;
        _addresses = addresses;
        _location = location;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModUpdateCheckResult> CheckAsync(
        IReadOnlyList<InstalledMod> mods,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);

        // Keyed by folder name, so compared like every other folder path on this OS.
        var state = new CheckState(StringComparer.FromComparison(_location.PathComparison));
        await CheckWorkshopAsync(mods, state, cancellationToken).ConfigureAwait(false);
        await CheckGitHubAsync(mods, state, cancellationToken).ConfigureAwait(false);

        var updates = new List<ModUpdateCandidate>();
        foreach (var mod in mods)
        {
            if (state.TryGetVersion(mod.Folder, out var remote) && _comparer.IsOutdated(mod, remote))
            {
                updates.Add(new ModUpdateCandidate(mod, mod.DisplayTitle(state.TitleOf(mod.Folder)), remote));
            }
        }

        var result = state.ToResult(updates);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Checked {CheckedCount} mods for updates: {UpdateCount} outdated, {ErrorCount} sources couldn't be asked",
                result.Versions.Count,
                updates.Count,
                result.Errors.Count);
        }

        return result;
    }

    private async Task CheckWorkshopAsync(IReadOnlyList<InstalledMod> mods, CheckState state, CancellationToken cancellationToken)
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
            _logger.LogWarning("Couldn't check Workshop mods for updates ({Kind}): {Error}", result.Error.Kind, result.Error.Message);
            state.Fail(result.Error.Message);
            return;
        }

        var lookups = result.Value.ToDictionary(lookup => lookup.Id);
        foreach (var mod in checkable)
        {
            var id = ((WorkshopModSource)mod.Source).WorkshopId;
            var lookup = lookups.GetValueOrDefault(id);
            if (lookup is { Status: WorkshopItemStatus.Banned })
            {
                state.Answer(
                    mod.Folder,
                    new RemoteModVersion(RemoteModVersionKind.Banned, lookup.Details?.TimeUpdated, BanReason: lookup.BanReason),
                    lookup.Details?.Title);
            }
            else if (mod.State?.TimeUpdated is null)
            {
                state.Answer(mod.Folder);
            }
            else if (lookup is { Status: WorkshopItemStatus.Ok, Details: { } details })
            {
                state.Answer(
                    mod.Folder,
                    new RemoteModVersion(
                        RemoteModVersionKind.Available,
                        details.TimeUpdated,
                        ChangeNotesUrl: _addresses.ChangeNotesPage(id)),
                    details.Title);
            }
            else
            {
                state.Answer(mod.Folder, RemoteModVersion.RemovedFromWorkshop);
            }
        }
    }

    private async Task CheckGitHubAsync(IReadOnlyList<InstalledMod> mods, CheckState state, CancellationToken cancellationToken)
    {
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

    /// <summary>
    /// What one check has found so far, by folder name.
    /// </summary>
    private sealed class CheckState
    {
        private readonly Dictionary<string, RemoteModVersion> _versions;
        private readonly Dictionary<string, string> _titles;
        private readonly HashSet<string> _answered;
        private readonly List<string> _errors = [];

        public CheckState(StringComparer folders)
        {
            _versions = new Dictionary<string, RemoteModVersion>(folders);
            _titles = new Dictionary<string, string>(folders);
            _answered = new HashSet<string>(folders);
        }

        public bool TryGetVersion(string folder, [MaybeNullWhen(false)] out RemoteModVersion version) =>
            _versions.TryGetValue(folder, out version);

        public string? TitleOf(string folder) => _titles.GetValueOrDefault(folder);

        public ModUpdateCheckResult ToResult(IReadOnlyList<ModUpdateCandidate> updates) =>
            new(updates, _versions, _errors, _answered);

        // The folder's source answered, with nothing to show for it (an unknown baseline that isn't banned).
        public void Answer(string folder) => _answered.Add(folder);

        // The folder's source answered with its newest version, and the title Steam gave, if any.
        public void Answer(string folder, RemoteModVersion version, string? title = null)
        {
            _answered.Add(folder);
            _versions[folder] = version;
            if (title is not null)
            {
                _titles[folder] = title;
            }
        }

        // A source couldn't be asked.
        public void Fail(string message) => _errors.Add(message);
    }
}