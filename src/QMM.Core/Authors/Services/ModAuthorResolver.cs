using QMM.Core.Authors.Abstractions;
using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.Authors.Services;

/// <summary>
/// <see cref="IModAuthorResolver" />: asks each source kind's <see cref="IModSourceAuthorResolver" /> in turn (Workshop,
/// then GitHub). A mod no kind answers for, and a lookup without an author, get the manifest's author.
/// </summary>
public sealed class ModAuthorResolver : IModAuthorResolver
{
    private readonly IReadOnlyList<IModSourceAuthorResolver> _resolvers;

    public ModAuthorResolver(IEnumerable<IModSourceAuthorResolver> resolvers)
    {
        ArgumentNullException.ThrowIfNull(resolvers);
        _resolvers = [.. resolvers];
    }

    /// <inheritdoc />
    public async Task<ModAuthorLookup> ResolveAsync(InstalledMod mod, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mod);

        return (await ResolveAllAsync([mod], cancellationToken).ConfigureAwait(false))[0];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ModAuthorLookup>> ResolveAllAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);

        var lookups = new ModAuthorLookup?[mods.Count];
        foreach (var resolver in _resolvers)
        {
            var answers = await resolver.ResolveAllAsync(mods, cancellationToken).ConfigureAwait(false);
            for (var index = 0; index < lookups.Length; index++)
            {
                lookups[index] ??= answers[index];
            }
        }

        return [.. mods.Select((mod, index) => lookups[index] is { Author: not null } lookup
            ? lookup
            : new ModAuthorLookup(ManifestAuthor(mod), lookups[index]?.Status ?? ModAuthorLookupStatus.Answered))];
    }

    private static ModAuthor? ManifestAuthor(InstalledMod mod) =>
        mod.Manifest.Manifest is { } manifest && (manifest.Author is not null || manifest.AuthorUrl is not null)
            ? new ModAuthor(manifest.Author, manifest.AuthorUrl)
            : null;
}