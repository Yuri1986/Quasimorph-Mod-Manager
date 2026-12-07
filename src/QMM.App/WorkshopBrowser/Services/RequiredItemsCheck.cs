using Microsoft.Extensions.Logging;

using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Models;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IRequiredItemsCheck" /> on <see cref="IWorkshopRequiredItemsResolver" /> and
/// <see cref="IRequiredItemsOffer" />. Only the added items' own required items are offered, not theirs in turn.
/// </summary>
public sealed class RequiredItemsCheck : IRequiredItemsCheck
{
    private readonly IWorkshopRequiredItemsResolver _resolver;
    private readonly IRequiredItemsOffer _offer;
    private readonly IOperationTracker _tracker;
    private readonly ILogger<RequiredItemsCheck> _logger;

    public RequiredItemsCheck(
        IWorkshopRequiredItemsResolver resolver,
        IRequiredItemsOffer offer,
        IOperationTracker tracker,
        ILogger<RequiredItemsCheck> logger)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(logger);
        _resolver = resolver;
        _offer = offer;
        _tracker = tracker;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<string?> CheckAsync(
        IReadOnlyList<QueueEntry> added,
        IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>>? known = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(added);

        var entries = added.Where(entry => entry.WorkshopId is not null).DistinctBy(entry => entry.WorkshopId).ToList();
        if (entries.Count == 0)
        {
            return null;
        }

        var requiredBy = new Dictionary<ulong, IReadOnlyList<WorkshopRequiredItem>>();
        var toFetch = new List<ulong>();
        foreach (var id in entries.Select(entry => entry.WorkshopId!.Value))
        {
            if (known is not null && known.TryGetValue(id, out var list))
            {
                requiredBy[id] = list;
            }
            else
            {
                toFetch.Add(id);
            }
        }

        var unknown = toFetch.Count > 0 ? await FetchAsync(toFetch, requiredBy, cancellationToken) : 0;

        var addedIds = entries.Select(entry => entry.WorkshopId!.Value).ToHashSet();
        var needing = entries
            .Where(entry => requiredBy.TryGetValue(entry.WorkshopId!.Value, out var list)
                && list.Any(item => !addedIds.Contains(item.Id)))
            .ToList();
        var required = needing
            .SelectMany(entry => requiredBy[entry.WorkshopId!.Value])
            .Where(item => !addedIds.Contains(item.Id))
            .DistinctBy(item => item.Id)
            .ToList();

        var notices = new List<string>();
        if (required.Count > 0
            && await _offer.OfferAsync([.. needing.Select(entry => entry.DisplayTitle)], required, cancellationToken) is { Length: > 0 } queued)
        {
            notices.Add(queued);
        }

        if (unknown > 0)
        {
            notices.Add(UnknownNotice(unknown));
        }

        return notices.Count == 0 ? null : string.Join(" ", notices);
    }

    // Reads the required items of the mods whose detail page wasn't seen into requiredBy; returns how many stay unknown.
    private async Task<int> FetchAsync(
        List<ulong> toFetch,
        Dictionary<ulong, IReadOnlyList<WorkshopRequiredItem>> requiredBy,
        CancellationToken cancellationToken)
    {
        var unknown = 0;
        using (_tracker.Begin(toFetch.Count == 1 ? "Checking required items" : $"Checking required items of {toFetch.Count} mods"))
        {
            foreach (var lookup in await _resolver.ResolveAsync(toFetch, cancellationToken))
            {
                if (lookup.Status == WorkshopRequiredItemsStatus.Found)
                {
                    requiredBy[lookup.Id] = lookup.Items;
                }
                else
                {
                    unknown++;
                }
            }
        }

        return unknown;
    }

    private string UnknownNotice(int unknown)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("The required items of {UnknownCount} added Workshop items are unknown", unknown);
        }

        return unknown == 1
            ? "Couldn't check one mod's required items; its Workshop page lists them."
            : $"Couldn't check the required items of {unknown} mods; their Workshop pages list them.";
    }
}