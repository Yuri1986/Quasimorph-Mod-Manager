using System.Collections.Concurrent;

using Microsoft.Extensions.Logging;

using QMM.Core.Authors.Abstractions;
using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Authors.Services;

/// <summary>
/// <see cref="IModSourceAuthorResolver" /> for Workshop mods: the item's creator from the Steam Web API and the persona
/// name from their public Steam profile. Keeps the authors it read in full (name and profile) for the run, so selecting
/// a mod again asks Steam nothing; an author it couldn't read in full is asked again next time. Several mods are asked
/// together, one details call per batch.
/// </summary>
public sealed class WorkshopAuthorResolver : IModSourceAuthorResolver
{
    // How many Steam profiles are read at the same time.
    private const int ProfileLookups = 4;

    private readonly IWorkshopApiClient _workshop;
    private readonly ISteamProfileClient _profiles;
    private readonly IWorkshopAddresses _addresses;
    private readonly ILogger<WorkshopAuthorResolver> _logger;
    private readonly ConcurrentDictionary<ulong, ModAuthor> _workshopAuthors = new();

    public WorkshopAuthorResolver(
        IWorkshopApiClient workshop,
        ISteamProfileClient profiles,
        IWorkshopAddresses addresses,
        ILogger<WorkshopAuthorResolver> logger)
    {
        ArgumentNullException.ThrowIfNull(workshop);
        ArgumentNullException.ThrowIfNull(profiles);
        ArgumentNullException.ThrowIfNull(addresses);
        ArgumentNullException.ThrowIfNull(logger);
        _workshop = workshop;
        _profiles = profiles;
        _addresses = addresses;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ModAuthorLookup?>> ResolveAllAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mods);

        var unknown = mods
            .Select(mod => mod.Source)
            .OfType<WorkshopModSource>()
            .Select(source => source.WorkshopId)
            .Where(id => !_workshopAuthors.ContainsKey(id))
            .Distinct()
            .ToList();
        var creators = await CreatorsAsync(unknown, cancellationToken).ConfigureAwait(false);
        var names = await PersonaNamesAsync(creators?.Values.OfType<ulong>().Distinct().ToList() ?? [], cancellationToken)
            .ConfigureAwait(false);
        return [.. mods.Select(mod => mod.Source is WorkshopModSource workshop ? Lookup(workshop.WorkshopId, creators, names) : null)];
    }

    private static ModAuthorLookup Answered(ModAuthor? author) => new(author, ModAuthorLookupStatus.Answered);

    // creators is null when Steam couldn't be asked; a creator's name is null when their profile couldn't be read. A
    // lookup without an author falls back to the manifest's.
    private ModAuthorLookup Lookup(
        ulong workshopId,
        IReadOnlyDictionary<ulong, ulong?>? creators,
        IReadOnlyDictionary<ulong, string?> names)
    {
        if (_workshopAuthors.TryGetValue(workshopId, out var known))
        {
            return Answered(known);
        }

        if (creators is null)
        {
            return new(null, ModAuthorLookupStatus.Failed);
        }

        if (creators.GetValueOrDefault(workshopId) is not { } creator)
        {
            return Answered(null);
        }

        var name = names.GetValueOrDefault(creator);
        var author = new ModAuthor(name, _addresses.ProfilePage(creator));
        if (name is null)
        {
            return new(author, ModAuthorLookupStatus.Failed);
        }

        _workshopAuthors[workshopId] = author;
        return Answered(author);
    }

    // Each item's creator (null when Steam names none), or null when the details call failed.
    private async Task<Dictionary<ulong, ulong?>?> CreatorsAsync(List<ulong> workshopIds, CancellationToken cancellationToken)
    {
        if (workshopIds.Count == 0)
        {
            return [];
        }

        var result = await _workshop.GetDetailsAsync(workshopIds, cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            _logger.LogWarning("Couldn't read the creators of Workshop items {WorkshopIds} ({Kind}): {Error}", workshopIds, result.Error.Kind, result.Error.Message);
            return null;
        }

        var creators = new Dictionary<ulong, ulong?>();
        foreach (var lookup in result.Value)
        {
            if (lookup is { Details.CreatorId: { } creator, Status: WorkshopItemStatus.Ok or WorkshopItemStatus.Banned })
            {
                creators[lookup.Id] = creator;
                continue;
            }

            creators[lookup.Id] = null;
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Workshop item {WorkshopId}: Steam named no creator", lookup.Id);
            }
        }

        return creators;
    }

    private async Task<Dictionary<ulong, string?>> PersonaNamesAsync(List<ulong> creators, CancellationToken cancellationToken)
    {
        var names = new ConcurrentDictionary<ulong, string?>();
        await Parallel.ForEachAsync(
            creators,
            new ParallelOptions { MaxDegreeOfParallelism = ProfileLookups, CancellationToken = cancellationToken },
            async (creator, token) => names[creator] = await _profiles.GetPersonaNameAsync(creator, token).ConfigureAwait(false))
            .ConfigureAwait(false);
        return new(names);
    }
}