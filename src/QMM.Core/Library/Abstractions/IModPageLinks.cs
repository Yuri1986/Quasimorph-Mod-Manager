using QMM.Core.Library.Models;

namespace QMM.Core.Library.Abstractions;

/// <summary>
/// The pages a mod's "Source page" button opens.
/// </summary>
public interface IModPageLinks
{
    /// <summary>
    /// The mod's page on the web: the Workshop item page or the GitHub repository; <see langword="null" /> for archive and
    /// manual mods.
    /// </summary>
    Uri? WebPage(ModSource source);

    /// <summary>
    /// The Workshop item page in the Steam client (<c>steam://</c>); <see langword="null" /> for every other source.
    /// </summary>
    Uri? SteamClientPage(ModSource source);

    /// <summary>
    /// The GitHub repository's page: <c>https://github.com/&lt;owner&gt;/&lt;repo&gt;</c>.
    /// </summary>
    Uri GitHubRepositoryPage(string owner, string repo);

    /// <summary>
    /// The GitHub user's or organization's page: <c>https://github.com/&lt;owner&gt;</c>.
    /// </summary>
    Uri GitHubOwnerPage(string owner);

    /// <summary>
    /// One release's page: <c>https://github.com/&lt;owner&gt;/&lt;repo&gt;/releases/tag/&lt;tag&gt;</c>, each part of
    /// the tag between slashes escaped.
    /// </summary>
    Uri GitHubReleasePage(string owner, string repo, string tag);

    /// <summary>
    /// The repository's releases page, or the installed release's page for a pinned mod
    /// (<c>.../releases/tag/&lt;tag&gt;</c>).
    /// </summary>
    Uri GitHubReleasesPage(GitHubModSource source);
}