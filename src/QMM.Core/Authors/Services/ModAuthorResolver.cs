using System.Collections.Concurrent;

using Microsoft.Extensions.Logging;

using QMM.Core.Authors.Abstractions;
using QMM.Core.Authors.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Authors.Services;

/// <summary>
/// <see cref="IModAuthorResolver" /> over the Steam Web API, Steam profiles, GitHub links and the manifest. Keeps the
/// Workshop authors it read in full (name and profile) for the run, so selecting a mod again asks Steam nothing; an
/// author it couldn't read in full is asked again next time.
/// </summary>
public sealed class ModAuthorResolver : IModAuthorResolver
{
    private readonly IWorkshopApiClient _workshop;
    private readonly ISteamProfileClient _profiles;
    private readonly IWorkshopAddresses _addresses;
    private readonly IModPageLinks _pageLinks;
    private readonly ILogger<ModAuthorResolver> _logger;
    private readonly ConcurrentDictionary<ulong, ModAuthor> _workshopAuthors = new();

    public ModAuthorResolver(
        IWorkshopApiClient workshop,
        ISteamProfileClient profiles,
        IWorkshopAddresses addresses,
        IModPageLinks pageLinks,
        ILogger<ModAuthorResolver> logger)
    {
        ArgumentNullException.ThrowIfNull(workshop);
        ArgumentNullException.ThrowIfNull(profiles);
        ArgumentNullException.ThrowIfNull(addresses);
        ArgumentNullException.ThrowIfNull(pageLinks);
        ArgumentNullException.ThrowIfNull(logger);
        _workshop = workshop;
        _profiles = profiles;
        _addresses = addresses;
        _pageLinks = pageLinks;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModAuthorLookup> ResolveAsync(InstalledMod mod, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mod);

        return mod.Source switch
        {
            WorkshopModSource workshop => await WorkshopAuthorAsync(mod, workshop.WorkshopId, cancellationToken).ConfigureAwait(false),
            GitHubModSource gitHub when !string.IsNullOrWhiteSpace(gitHub.Owner) =>
                Answered(new ModAuthor(gitHub.Owner, _pageLinks.GitHubOwnerPage(gitHub.Owner))),
            _ => Answered(ManifestAuthor(mod)),
        };
    }

    private static ModAuthorLookup Answered(ModAuthor? author) => new(author, ModAuthorLookupStatus.Answered);

    private static ModAuthor? ManifestAuthor(InstalledMod mod) =>
        mod.Manifest.Manifest is { } manifest && (manifest.Author is not null || manifest.AuthorUrl is not null)
            ? new ModAuthor(manifest.Author, manifest.AuthorUrl)
            : null;

    private async Task<ModAuthorLookup> WorkshopAuthorAsync(InstalledMod mod, ulong workshopId, CancellationToken cancellationToken)
    {
        if (_workshopAuthors.TryGetValue(workshopId, out var known))
        {
            return Answered(known);
        }

        var result = await _workshop.GetDetailsAsync([workshopId], cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            // The transport has logged the failure.
            return new(ManifestAuthor(mod), ModAuthorLookupStatus.Failed);
        }

        if (result.Value.SingleOrDefault() is not { Details.CreatorId: { } creator, Status: WorkshopItemStatus.Ok or WorkshopItemStatus.Banned })
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Workshop item {WorkshopId}: Steam named no creator", workshopId);
            }

            return Answered(ManifestAuthor(mod));
        }

        var name = await _profiles.GetPersonaNameAsync(creator, cancellationToken).ConfigureAwait(false);
        var author = new ModAuthor(name, _addresses.ProfilePage(creator));
        if (name is null)
        {
            return new(author, ModAuthorLookupStatus.Failed);
        }

        _workshopAuthors[workshopId] = author;
        return Answered(author);
    }
}