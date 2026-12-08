using System.Globalization;

using QMM.Core.GameDetection.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Workshop.Abstractions;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModPageLinks" /> for Steam Community and GitHub.
/// </summary>
public sealed class ModPageLinks : IModPageLinks
{
    private readonly IWorkshopAddresses _addresses;

    public ModPageLinks(IWorkshopAddresses addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        _addresses = addresses;
    }

    /// <inheritdoc />
    public Uri? WebPage(ModSource source) => source switch
    {
        WorkshopModSource workshop => _addresses.DetailPage(workshop.WorkshopId),
        GitHubModSource gitHub => GitHubRepositoryPage(gitHub.Owner, gitHub.Repo),
        _ => null,
    };

    /// <inheritdoc />
    public Uri? SteamClientPage(ModSource source) => source is WorkshopModSource workshop
        ? new Uri(string.Create(CultureInfo.InvariantCulture, $"{QuasimorphGame.SteamClientItemPagePrefix}{workshop.WorkshopId}"))
        : null;

    /// <inheritdoc />
    public Uri GitHubRepositoryPage(string owner, string repo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return new Uri($"{GitHubOwnerPage(owner).AbsoluteUri}/{Uri.EscapeDataString(repo)}");
    }

    /// <inheritdoc />
    public Uri GitHubOwnerPage(string owner)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        return new Uri($"https://github.com/{Uri.EscapeDataString(owner)}");
    }

    /// <inheritdoc />
    public Uri GitHubReleasesPage(GitHubModSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var releases = GitHubRepositoryPage(source.Owner, source.Repo).AbsoluteUri + "/releases";
        return new Uri(source.Pinned
            ? $"{releases}/tag/{string.Join('/', source.Tag.Split('/').Select(Uri.EscapeDataString))}"
            : releases);
    }
}