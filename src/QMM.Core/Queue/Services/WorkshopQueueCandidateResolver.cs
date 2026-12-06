using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.Core.Library.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.Time.Abstractions;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Queue.Services;

/// <summary>
/// <see cref="IWorkshopQueueCandidateResolver" /> on <see cref="IWorkshopApiClient" />.
/// </summary>
public sealed class WorkshopQueueCandidateResolver : IWorkshopQueueCandidateResolver
{
    private readonly IWorkshopApiClient _api;
    private readonly IClock _clock;
    private readonly ILogger<WorkshopQueueCandidateResolver> _logger;

    public WorkshopQueueCandidateResolver(
        IWorkshopApiClient api,
        IClock clock,
        ILogger<WorkshopQueueCandidateResolver> logger)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(logger);
        _api = api;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<WorkshopQueueCandidates> ResolveAsync(IReadOnlyList<ulong> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var distinct = ids.Distinct().ToList();
        if (distinct.Count == 0)
        {
            return new WorkshopQueueCandidates([], [], null);
        }

        var now = _clock.UtcNow;
        var result = await _api.GetDetailsAsync(distinct, cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            _logger.LogWarning("Couldn't read Workshop details for {WorkshopIds}: {Error}", distinct, result.Error.Message);
            return new WorkshopQueueCandidates(
                [.. distinct.Select(id => new QueueEntry(new WorkshopModSource(id), string.Empty, null, now))],
                [],
                $"Couldn't read the items' details from Steam ({result.Error.Message}). They are queued without titles.");
        }

        var entries = new List<QueueEntry>();
        var rejected = new List<RejectedInput>();
        foreach (var lookup in result.Value)
        {
            var text = lookup.Id.ToString(CultureInfo.InvariantCulture);
            switch (lookup.Status)
            {
                case WorkshopItemStatus.Ok when lookup.Details is { } details:
                    entries.Add(new QueueEntry(new WorkshopModSource(lookup.Id), details.Title, details.TimeUpdated, now));
                    break;
                case WorkshopItemStatus.WrongApp:
                    rejected.Add(new RejectedInput(text, WorkshopItemLookup.WrongAppReason));
                    break;
                case WorkshopItemStatus.Banned:
                    rejected.Add(new RejectedInput(text, lookup.BannedDescription));
                    break;
                default:
                    rejected.Add(new RejectedInput(text, WorkshopItemLookup.UnavailableReason));
                    break;
            }
        }

        return new WorkshopQueueCandidates(entries, rejected, null);
    }
}