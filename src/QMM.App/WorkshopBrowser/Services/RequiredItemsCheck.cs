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
public sealed class RequiredItemsCheck(
    IWorkshopRequiredItemsResolver resolver,
    IRequiredItemsOffer offer,
    IOperationTracker tracker,
    ILogger<RequiredItemsCheck> logger) : IRequiredItemsCheck
{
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

        var unknown = 0;
        if (toFetch.Count > 0)
        {
            using (tracker.Begin(toFetch.Count == 1 ? "Checking required items" : $"Checking required items of {toFetch.Count} mods"))
            {
                foreach (var lookup in await resolver.ResolveAsync(toFetch, cancellationToken))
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
        }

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
            && await offer.OfferAsync([.. needing.Select(entry => entry.DisplayTitle)], required, cancellationToken) is { Length: > 0 } queued)
        {
            notices.Add(queued);
        }

        if (unknown > 0)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("The required items of {UnknownCount} added Workshop items are unknown", unknown);
            }

            notices.Add(unknown == 1
                ? "Couldn't check one mod's required items; its Workshop page lists them."
                : $"Couldn't check the required items of {unknown} mods; their Workshop pages list them.");
        }

        return notices.Count == 0 ? null : string.Join(" ", notices);
    }
}