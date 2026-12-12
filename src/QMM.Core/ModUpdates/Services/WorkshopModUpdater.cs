using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Models;
using QMM.Core.WorkshopApi.Abstractions;

namespace QMM.Core.ModUpdates.Services;

/// <summary>
/// <see cref="IModSourceUpdater" /> for Workshop mods that aren't pinned, one tile per item: reads their details through
/// <see cref="IWorkshopApiClient" />, plans each through <see cref="IWorkshopInstallPlanner" /> and installs the accepted
/// ones in one <see cref="IWorkshopItemsInstaller" /> call.
/// </summary>
public sealed class WorkshopModUpdater : IModSourceUpdater
{
    /// <summary>
    /// The error of a Workshop item Steam no longer has.
    /// </summary>
    public const string RemovedReason = "It was removed from the Workshop.";

    private readonly IWorkshopApiClient _api;
    private readonly IWorkshopInstallPlanner _planner;
    private readonly IWorkshopItemsInstaller _installer;
    private readonly ILogger<WorkshopModUpdater> _logger;

    public WorkshopModUpdater(
        IWorkshopApiClient api,
        IWorkshopInstallPlanner planner,
        IWorkshopItemsInstaller installer,
        ILogger<WorkshopModUpdater> logger)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(planner);
        ArgumentNullException.ThrowIfNull(installer);
        ArgumentNullException.ThrowIfNull(logger);
        _api = api;
        _planner = planner;
        _installer = installer;
        _logger = logger;
    }

    /// <inheritdoc />
    public void ReportWaiting(IReadOnlyList<InstalledMod> mods, ModUpdateRunState run)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(run);

        foreach (var mod in Select(mods))
        {
            run.Report(Item(mod), ModUpdateItemStage.Waiting);
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(
        IReadOnlyList<InstalledMod> mods,
        ModUpdateRunState run,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(run);

        var workshopMods = Select(mods);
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
                run.Fail(Item(mod), $"Couldn't read its details from Steam ({details.Error.Message}).");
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
                    run.Fail(Item(mod), rejected.Reason);
                    break;
            }
        }

        foreach (var request in requests)
        {
            run.Report(Item(request.Id, request.Title), ModUpdateItemStage.Downloading);
        }

        // SteamCMD downloads every item in one call, then the items are installed one by one: the first outcome
        // means the download is over, so the items still open are being installed.
        var open = requests.ToDictionary(request => request.Id);
        var downloaded = false;
        await foreach (var outcome in _installer.InstallAsync(requests, progress, cancellationToken).ConfigureAwait(false))
        {
            open.Remove(outcome.Id);
            if (!downloaded)
            {
                downloaded = true;
                foreach (var request in open.Values)
                {
                    run.Report(Item(request.Id, request.Title), ModUpdateItemStage.Installing);
                }
            }

            run.Record(Item(outcome.Id, outcome.Title), outcome.Status, outcome.Error, outcome.Warnings);
        }
    }

    // A pinned mod keeps its copy even when a caller passes it; one tile per item.
    private static List<InstalledMod> Select(IReadOnlyList<InstalledMod> mods) =>
        [.. mods
            .Where(mod => mod.Source is WorkshopModSource { Pinned: false })
            .GroupBy(mod => ((WorkshopModSource)mod.Source).WorkshopId)
            .Select(group => group.First())];

    private static ModUpdateItem Item(InstalledMod mod) =>
        new(((WorkshopModSource)mod.Source).Key, mod.DisplayTitle(), ModUpdateItemKind.Workshop);

    private static ModUpdateItem Item(ulong id, string title) => new(new WorkshopModSource(id).Key, title, ModUpdateItemKind.Workshop);
}