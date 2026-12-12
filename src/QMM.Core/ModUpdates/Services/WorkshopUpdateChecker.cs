using Microsoft.Extensions.Logging;

using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.ModUpdates.Services;

/// <summary>
/// <see cref="IModSourceUpdateChecker" /> for Workshop mods: one <see cref="IWorkshopApiClient" /> details call for all
/// of them, pinned or not, so a ban shows on every one.
/// </summary>
public sealed class WorkshopUpdateChecker : IModSourceUpdateChecker
{
    private readonly IWorkshopApiClient _workshop;
    private readonly IWorkshopAddresses _addresses;
    private readonly ILogger<WorkshopUpdateChecker> _logger;

    public WorkshopUpdateChecker(IWorkshopApiClient workshop, IWorkshopAddresses addresses, ILogger<WorkshopUpdateChecker> logger)
    {
        ArgumentNullException.ThrowIfNull(workshop);
        ArgumentNullException.ThrowIfNull(addresses);
        ArgumentNullException.ThrowIfNull(logger);
        _workshop = workshop;
        _addresses = addresses;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task CheckAsync(IReadOnlyList<InstalledMod> mods, ModUpdateCheckState state, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(state);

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
}