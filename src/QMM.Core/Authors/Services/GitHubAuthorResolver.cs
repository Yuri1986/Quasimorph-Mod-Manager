using QMM.Core.Authors.Abstractions;
using QMM.Core.Authors.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Authors.Services;

/// <summary>
/// <see cref="IModSourceAuthorResolver" /> for GitHub mods: the repository owner, linked to their GitHub page. A mod
/// whose recorded owner is empty is left to its manifest.
/// </summary>
public sealed class GitHubAuthorResolver : IModSourceAuthorResolver
{
    private readonly IModPageLinks _pageLinks;

    public GitHubAuthorResolver(IModPageLinks pageLinks)
    {
        ArgumentNullException.ThrowIfNull(pageLinks);
        _pageLinks = pageLinks;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<ModAuthorLookup?>> ResolveAllAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mods);

        IReadOnlyList<ModAuthorLookup?> lookups =
        [
            .. mods.Select(mod => mod.Source is GitHubModSource gitHub && !string.IsNullOrWhiteSpace(gitHub.Owner)
                ? new ModAuthorLookup(new ModAuthor(gitHub.Owner, _pageLinks.GitHubOwnerPage(gitHub.Owner)), ModAuthorLookupStatus.Answered)
                : null),
        ];
        return Task.FromResult(lookups);
    }
}