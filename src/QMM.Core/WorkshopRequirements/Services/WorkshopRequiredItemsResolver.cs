using Microsoft.Extensions.Logging;

using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Models;

namespace QMM.Core.WorkshopRequirements.Services;

/// <summary>
/// <see cref="IWorkshopRequiredItemsResolver" /> on <see cref="IWorkshopRequiredItemsClient" />, paced with
/// <see cref="TimeProvider" />.
/// </summary>
public sealed class WorkshopRequiredItemsResolver(
    IWorkshopRequiredItemsClient client,
    WorkshopRequirementsOptions options,
    TimeProvider time,
    ILogger<WorkshopRequiredItemsResolver> logger) : IWorkshopRequiredItemsResolver
{
    /// <summary>
    /// The error of an item left out because the check reached <see cref="WorkshopRequirementsOptions.MaxPagesPerCheck" />.
    /// </summary>
    public const string TooManyPagesError = "Not checked: too many items at once.";

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkshopRequiredItemsLookup>> ResolveAsync(
        IReadOnlyList<ulong> ids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        var lookups = new List<WorkshopRequiredItemsLookup>();
        var rateLimited = false;
        var requests = 0;
        foreach (var id in ids.Distinct())
        {
            if (rateLimited)
            {
                lookups.Add(WorkshopRequiredItemsLookup.RateLimited(id));
                continue;
            }

            if (requests >= options.MaxPagesPerCheck)
            {
                lookups.Add(WorkshopRequiredItemsLookup.Unknown(id, TooManyPagesError));
                continue;
            }

            if (requests > 0)
            {
                await Task.Delay(options.DelayBetweenPages, time, cancellationToken).ConfigureAwait(false);
            }

            requests++;
            var lookup = await client.GetAsync(id, cancellationToken).ConfigureAwait(false);
            lookups.Add(lookup);
            if (lookup.Status == WorkshopRequiredItemsStatus.RateLimited)
            {
                rateLimited = true;
                logger.LogWarning("Steam is limiting requests; the required items of the remaining Workshop items stay unknown");
            }
            else if (lookup.Status == WorkshopRequiredItemsStatus.Unknown)
            {
                logger.LogWarning("Couldn't read the required items of Workshop item {WorkshopId}: {Error}", id, lookup.Error);
            }
        }

        return lookups;
    }
}