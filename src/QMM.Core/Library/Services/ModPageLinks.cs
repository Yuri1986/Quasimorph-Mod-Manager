using System.Globalization;

using QMM.Core.GameDetection.Models;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Workshop.Abstractions;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModPageLinks" /> for Steam Community and GitHub; GitHub addresses are built by <see cref="IGitHubUrls" />.
/// </summary>
public sealed class ModPageLinks : IModPageLinks
{
    private readonly IWorkshopAddresses _addresses;
    private readonly IGitHubUrls _gitHubUrls;

    public ModPageLinks(IWorkshopAddresses addresses, IGitHubUrls gitHubUrls)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        ArgumentNullException.ThrowIfNull(gitHubUrls);
        _addresses = addresses;
        _gitHubUrls = gitHubUrls;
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
    public Uri GitHubRepositoryPage(string owner, string repo) => _gitHubUrls.RepositoryPage(owner, repo);

    /// <inheritdoc />
    public Uri GitHubOwnerPage(string owner) => _gitHubUrls.OwnerPage(owner);

    /// <inheritdoc />
    public Uri GitHubReleasePage(string owner, string repo, string tag) => _gitHubUrls.ReleasePage(owner, repo, tag);

    /// <inheritdoc />
    public Uri GitHubReleasesPage(GitHubModSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return source.Pinned
            ? _gitHubUrls.ReleasePage(source.Owner, source.Repo, source.Tag)
            : _gitHubUrls.ReleasesPage(source.Owner, source.Repo);
    }
}