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
        // A pinned mod keeps its copy even when a caller passes it.
        var workshopMods = mods
            .Where(mod => mod.Source is WorkshopModSource { Pinned: false })
            .GroupBy(mod => ((WorkshopModSource)mod.Source).WorkshopId)
            .Select(group => group.First())
            .ToList();
        // Grouped like the update check, so each group installs the release the check found for it.
        var repositories = mods
            .Where(mod => mod.Source is GitHubModSource { Pinned: false })
            .GroupBy(mod => ((GitHubModSource)mod.Source).ReleaseKey, GitHubModSource.KeyComparer)
            .ToList();
        foreach (var mod in workshopMods)
        {
            run.Report(WorkshopItem(mod), ModUpdateItemStage.Waiting);
        }

        foreach (var repository in repositories)
        {
            run.Report(GitHubItem(repository), ModUpdateItemStage.Waiting);
        }

        await UpdateWorkshopAsync(workshopMods, run, progress, cancellationToken).ConfigureAwait(false);
        await UpdateGitHubAsync(repositories, run, progress, cancellationToken).ConfigureAwait(false);
        return new ModUpdateResult(run.Updated, run.Failures, run.Cancelled, run.Warnings);
    }

    private static UpdateItem WorkshopItem(InstalledMod mod) =>
        new(((WorkshopModSource)mod.Source).Key, mod.DisplayTitle(), ModUpdateItemKind.Workshop);

    private static UpdateItem WorkshopItem(ulong id, string title) => new(new WorkshopModSource(id).Key, title, ModUpdateItemKind.Workshop);

    // The same repository with and without pre-releases is two groups, so the second one gets its own tile.
    private static UpdateItem GitHubItem(IEnumerable<InstalledMod> repository)
    {
        var source = (GitHubModSource)repository.First().Source;
        return new UpdateItem(source.ReleaseKey, string.Join(", ", repository.Select(mod => mod.DisplayTitle())), ModUpdateItemKind.GitHub);
    }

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
            _logger.LogWarning("Couldn't read Workshop details before updating ({Kind}): {Error}", details.Error.Kind, details.Error.Message);
            foreach (var mod in workshopMods)
            {
                Fail(run, WorkshopItem(mod), $"Couldn't read its details from Steam ({details.Error.Message}).");
            }

            return;
        }

        var lookups = details.Value.ToDictionary(lookup => lookup.Id);
        var requests = new List<WorkshopInstallRequest>();
        foreach (var mod in workshopMods)
        {
            var id = ((WorkshopModSource)mod.Source).WorkshopId;
            var plan = _planner.Plan(id, mod.DisplayTitle(), lookups.GetValueOrDefault(id), RemovedReason);
            switch (plan)
            {
                case WorkshopInstallAccepted accepted:
                    requests.Add(accepted.Request);
                    break;
                case WorkshopInstallRejected rejected:
                    Fail(run, WorkshopItem(mod), rejected.Reason);
                    break;
            }
        }

        foreach (var request in requests)
        {
            run.Report(WorkshopItem(request.Id, request.Title), ModUpdateItemStage.Downloading);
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
                    run.Report(WorkshopItem(request.Id, request.Title), ModUpdateItemStage.Installing);
                }
            }

            Record(run, WorkshopItem(outcome.Id, outcome.Title), outcome.Status, outcome.Error, outcome.Warnings);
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
            var item = GitHubItem(repository);
            run.Report(item, ModUpdateItemStage.Downloading);
            var outcome = await _gitHubInstaller.UpdateAsync([.. repository], progress, cancellationToken).ConfigureAwait(false);
            // A group that installed only partly (a cancelled part is named in its warnings) counts only the mods
            // really updated.
            var recordedTitle = outcome.Status == InstallOutcomeStatus.Installed && outcome.UpdatedTitles is { Count: > 0 } updated
                ? string.Join(", ", updated)
                : item.Title;
            // A group that failed only partly still changed folders: its updated mods count, so the library is
            // refreshed, while the group stays failed.
            if (outcome.Status == InstallOutcomeStatus.Failed && outcome.UpdatedTitles is { Count: > 0 } partly)
            {
                run.Updated.Add(string.Join(", ", partly));
            }

            Record(run, item with { Title = recordedTitle }, outcome.Status, outcome.Error, outcome.Warnings);
        }
    }

    private void Record(
        RunState run,
        UpdateItem item,
        InstallOutcomeStatus status,
        string? error,
        IReadOnlyList<string> warnings)
    {
        run.Warnings.AddRange(warnings);
        switch (status)
        {
            case InstallOutcomeStatus.Installed:
                run.Updated.Add(item.Title);
                run.Report(item, ModUpdateItemStage.Updated);
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Updated {Mod}", item.Title);
                }

                break;
            case InstallOutcomeStatus.Cancelled:
                run.Cancelled.Add(item.Title);
                run.Report(item, ModUpdateItemStage.Cancelled);
                break;
            default:
                // The Workshop and GitHub installers logged the failure where it happened.
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Couldn't update {Mod}: {Error}", item.Title, error);
                }

                RecordFailure(run, item, error ?? string.Empty);
                break;
        }
    }

    private void Fail(RunState run, UpdateItem item, string error)
    {
        _logger.LogWarning("Couldn't update {Mod}: {Error}", item.Title, error);
        RecordFailure(run, item, error);
    }

    private static void RecordFailure(RunState run, UpdateItem item, string error)
    {
        run.Failures.Add(new InstallFailure(item.Title, error));
        run.Report(item, ModUpdateItemStage.Failed, error);
    }

    /// <summary>
    /// One tile of the update dialog: a Workshop item or a GitHub update group.
    /// </summary>
    private sealed record UpdateItem(string Key, string Title, ModUpdateItemKind Kind);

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

        public void Report(UpdateItem item, ModUpdateItemStage stage, string? error = null) =>
            _items?.Report(new ModUpdateItemProgress(item.Key, item.Title, item.Kind, stage, error));

        public List<string> Updated { get; } = [];

        public List<InstallFailure> Failures { get; } = [];

        public List<string> Cancelled { get; } = [];

        public List<string> Warnings { get; } = [];
    }
}