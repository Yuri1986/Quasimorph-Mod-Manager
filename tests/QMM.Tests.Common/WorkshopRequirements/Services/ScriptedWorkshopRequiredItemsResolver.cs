using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Models;

namespace QMM.Tests.Common.WorkshopRequirements.Services;

/// <summary>
/// An <see cref="IWorkshopRequiredItemsResolver" /> that answers from <see cref="Lookups" /> (an item without an entry
/// has no required items) and records the IDs it was asked for.
/// </summary>
public sealed class ScriptedWorkshopRequiredItemsResolver : IWorkshopRequiredItemsResolver
{
    private readonly List<IReadOnlyList<ulong>> _requests = [];

    /// <summary>
    /// The answer per item.
    /// </summary>
    public Dictionary<ulong, WorkshopRequiredItemsLookup> Lookups { get; } = [];

    /// <summary>
    /// The IDs of each call, in order.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<ulong>> Requests => _requests;

    /// <summary>
    /// Makes <paramref name="id" />'s page list <paramref name="required" />.
    /// </summary>
    public ScriptedWorkshopRequiredItemsResolver With(ulong id, params WorkshopRequiredItem[] required)
    {
        Lookups[id] = WorkshopRequiredItemsLookup.Found(id, required);
        return this;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<WorkshopRequiredItemsLookup>> ResolveAsync(
        IReadOnlyList<ulong> ids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        _requests.Add([.. ids]);
        IReadOnlyList<WorkshopRequiredItemsLookup> answer =
            [.. ids.Distinct().Select(id => Lookups.GetValueOrDefault(id) ?? WorkshopRequiredItemsLookup.Found(id, []))];
        return Task.FromResult(answer);
    }
}