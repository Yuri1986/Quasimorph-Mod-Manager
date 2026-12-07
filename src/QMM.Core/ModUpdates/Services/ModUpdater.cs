using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Models;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.ModUpdates.Services;

/// <summary>
/// <see cref="IModUpdater" /> on <see cref="IWorkshopApiClient" /> and <see cref="IWorkshopItemsInstaller" /> for
/// Workshop mods, and <see cref="IGitHubReleaseInstaller.UpdateAsync" /> for GitHub mods, one call per update group.
/// </summary>
public sealed class ModUpdater : IModUpdater
{
    /// <summary>
    /// The error of a Workshop item Steam no longer has.
    /// </summary>
    public const string RemovedReason = "It was removed from the Workshop.";

    private readonly IWorkshopApiClient _api;
    private readonly IWorkshopInstallPlanner _planner;
    private readonly IWorkshopItemsInstaller _workshopInstaller;
    private readonly IGitHubReleaseInstaller _gitHubInstaller;
    private readonly ILogger<ModUpdater> _logger;

    public ModUpdater(
        IWorkshopApiClient api,
        IWorkshopInstallPlanner planner,
        IWorkshopItemsInstaller workshopInstaller,
        IGitHubReleaseInstaller gitHubInstaller,
        ILogger<ModUpdater> logger)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(planner);
        ArgumentNullException.ThrowIfNull(workshopInstaller);
        ArgumentNullException.ThrowIfNull(gitHubInstaller);
        ArgumentNullException.ThrowIfNull(logger);
        _api = api;
        _planner = planner;
        _workshopInstaller = workshopInstaller;
        _gitHubInstaller = gitHubInstaller;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModUpdateResult> UpdateAsync(
        IReadOnlyList<InstalledMod> mods,
        IProgress<string>? progress = null,
        IProgress<ModUpdateItemProgress>? items = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);

        var run = new RunState(items);
        var workshopMods = mods
            .Where(mod => mod.Source is WorkshopModSource)
            .GroupBy(mod => ((WorkshopModSource)mod.Source).WorkshopId)
            .Select(group => group.First())
            .ToList();
        // Grouped like the update check, so each group installs the release the check found for it.
        var repositories = mods
            .Where(mod => mod.Source is GitHubModSource { Pinned: false })
            .GroupBy(mod => ((GitHubModSource)mod.Source).ReleaseKey, StringComparer.OrdinalIgnoreCase)
            .ToList();
        foreach (var mod in workshopMods)
        {
            run.Report(WorkshopKey(mod), mod.DisplayTitle(), isGitHub: false, ModUpdateItemStage.Waiting);
        }

        foreach (var repository in repositories)
        {
            run.Report(GitHubKey(repository), TitleOf(repository), isGitHub: true, ModUpdateItemStage.Waiting);
        }

        await UpdateWorkshopAsync(workshopMods, run, progress, cancellationToken).ConfigureAwait(false);
        await UpdateGitHubAsync(repositories, run, progress, cancellationToken).ConfigureAwait(false);
        return new ModUpdateResult(run.Updated, run.Failures, run.Cancelled, run.Warnings);
    }

    private static string WorkshopKey(InstalledMod mod) => ((WorkshopModSource)mod.Source).Key;

    private static string WorkshopKey(ulong id) => new WorkshopModSource(id).Key;

    // The same repository with and without pre-releases is two groups, so the second one gets its own tile.
    private static string GitHubKey(IEnumerable<InstalledMod> repository)
    {
        var source = (GitHubModSource)repository.First().Source;
        return source.IncludePrerelease ? $"{source.Key}/prerelease" : source.Key;
    }

    private static string TitleOf(IEnumerable<InstalledMod> repository) =>
        string.Join(", ", repository.Select(mod => mod.DisplayTitle()));

    private async Task UpdateWorkshopAsync(
        List<InstalledMod> workshopMods,
        RunState run,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        if (workshopMods.Count == 0)
        {
            return;
        }

        progress?.Report(string.Create(CultureInfo.InvariantCulture, $"Reading details of {workshopMods.Count} Workshop items"));
        var ids = workshopMods.Select(mod => ((WorkshopModSource)mod.Source).WorkshopId).ToList();
        var details = await _api.GetDetailsAsync(ids, cancellationToken).ConfigureAwait(false);
        if (!details.IsSuccess)
        {
            _logger.LogWarning("Couldn't read Workshop details before updating: {Error}", details.Error.Message);
            foreach (var mod in workshopMods)
            {
                Fail(run, WorkshopKey(mod), mod.DisplayTitle(), false, $"Couldn't read its details from Steam ({details.Error.Message}).");
            }

            return;
        }

        var lookups = details.Value.ToDictionary(lookup => lookup.Id);
        var requests = new List<WorkshopInstallRequest>();
        foreach (var mod in workshopMods)
        {
            var id = ((WorkshopModSource)mod.Source).WorkshopId;
            var plan = _planner.Plan(id, mod.DisplayTitle(), lookups.GetValueOrDefault(id), RemovedReason);
            if (plan.Request is { } request)
            {
                requests.Add(request);
            }
            else
            {
                Fail(run, WorkshopKey(mod), mod.DisplayTitle(), false, plan.Reason ?? RemovedReason);
            }
        }

        foreach (var request in requests)
        {
            run.Report(WorkshopKey(request.Id), request.Title, isGitHub: false, ModUpdateItemStage.Downloading);
        }

        // SteamCMD downloads every item in one call, then the items are installed one by one: the first outcome
        // means the download is over, so the items still open are being installed.
        var open = requests.ToDictionary(request => request.Id);
        var downloaded = false;
        await foreach (var outcome in _workshopInstaller.InstallAsync(requests, progress, cancellationToken).ConfigureAwait(false))
        {
            open.Remove(outcome.Id);
            if (!downloaded)
            {
                downloaded = true;
                foreach (var request in open.Values)
                {
                    run.Report(WorkshopKey(request.Id), request.Title, isGitHub: false, ModUpdateItemStage.Installing);
                }
            }

            Record(run, WorkshopKey(outcome.Id), outcome.Title, false, outcome.Status, outcome.Error, outcome.Warnings);
        }
    }

    private async Task UpdateGitHubAsync(
        List<IGrouping<string, InstalledMod>> repositories,
        RunState run,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        foreach (var repository in repositories)
        {
            var key = GitHubKey(repository);
            var title = TitleOf(repository);
            run.Report(key, title, isGitHub: true, ModUpdateItemStage.Downloading);
            var outcome = await _gitHubInstaller.UpdateAsync([.. repository], progress, cancellationToken).ConfigureAwait(false);
            // A group that installed only partly (a cancelled part is named in its warnings) counts only the mods
            // really updated.
            var recordedTitle = outcome.Status == InstallOutcomeStatus.Installed && outcome.UpdatedTitles is { Count: > 0 } updated
                ? string.Join(", ", updated)
                : title;
            // A group that failed only partly still changed folders: its updated mods count, so the library is
            // refreshed, while the group stays failed.
            if (outcome.Status == InstallOutcomeStatus.Failed && outcome.UpdatedTitles is { Count: > 0 } partly)
            {
                run.Updated.Add(string.Join(", ", partly));
            }

            Record(run, key, recordedTitle, true, outcome.Status, outcome.Error, outcome.Warnings);
        }
    }

    private void Record(
        RunState run,
        string key,
        string title,
        bool isGitHub,
        InstallOutcomeStatus status,
        string? error,
        IReadOnlyList<string> warnings)
    {
        run.Warnings.AddRange(warnings);
        switch (status)
        {
            case InstallOutcomeStatus.Installed:
                run.Updated.Add(title);
                run.Report(key, title, isGitHub, ModUpdateItemStage.Updated);
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Updated {Mod}", title);
                }

                break;
            case InstallOutcomeStatus.Cancelled:
                run.Cancelled.Add(title);
                run.Report(key, title, isGitHub, ModUpdateItemStage.Cancelled);
                break;
            default:
                // The Workshop and GitHub installers logged the failure where it happened.
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Couldn't update {Mod}: {Error}", title, error);
                }

                Report(run, key, title, isGitHub, error ?? string.Empty);
                break;
        }
    }

    private void Fail(RunState run, string key, string title, bool isGitHub, string error)
    {
        _logger.LogWarning("Couldn't update {Mod}: {Error}", title, error);
        Report(run, key, title, isGitHub, error);
    }

    private static void Report(RunState run, string key, string title, bool isGitHub, string error)
    {
        run.Failures.Add(new InstallFailure(title, error));
        run.Report(key, title, isGitHub, ModUpdateItemStage.Failed, error);
    }

    /// <summary>
    /// What one run has done so far.
    /// </summary>
    private sealed class RunState
    {
        private readonly IProgress<ModUpdateItemProgress>? _items;

        public RunState(IProgress<ModUpdateItemProgress>? items)
        {
            _items = items;
        }

        public void Report(string key, string title, bool isGitHub, ModUpdateItemStage stage, string? error = null) =>
            _items?.Report(new ModUpdateItemProgress(key, title, isGitHub, stage, error));

        public List<string> Updated { get; } = [];

        public List<InstallFailure> Failures { get; } = [];

        public List<string> Cancelled { get; } = [];

        public List<string> Warnings { get; } = [];
    }
}