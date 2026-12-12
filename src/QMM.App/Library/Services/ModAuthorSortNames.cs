using QMM.App.Library.Abstractions;
using QMM.Core.Authors.Abstractions;
using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IModAuthorSortNames" /> over the author resolver. Its state (the names, and the folders answered or
/// failed this run) belongs to the one sort menu that takes it, so it is transient; it holds nothing to dispose.
/// </summary>
public sealed class ModAuthorSortNames : IModAuthorSortNames
{
    private readonly IModAuthorResolver _authorResolver;

    // Known authors' names by mod folder, and the folders whose author was answered this run (known or not). A folder
    // whose lookup failed keeps its fallback name meanwhile and is asked again with the next lookup (when mods come into
    // the list, or the order is chosen again), not at once.
    private readonly Dictionary<string, string> _authors = new(StringComparer.Ordinal);
    private readonly HashSet<string> _askedAuthors = new(StringComparer.Ordinal);
    private readonly HashSet<string> _failedAuthors = new(StringComparer.Ordinal);

    public ModAuthorSortNames(IModAuthorResolver authorResolver)
    {
        ArgumentNullException.ThrowIfNull(authorResolver);
        _authorResolver = authorResolver;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, string> Names => _authors;

    /// <inheritdoc />
    public IReadOnlyList<InstalledMod> TakeLookups(IEnumerable<InstalledMod> mods)
    {
        ArgumentNullException.ThrowIfNull(mods);

        // Mods not asked about yet; when there are any, the failed ones are asked again with them.
        var unasked = mods
            .Where(mod => !_askedAuthors.Contains(mod.Folder))
            .ToList();
        if (unasked.All(mod => _failedAuthors.Contains(mod.Folder)))
        {
            return [];
        }

        _failedAuthors.Clear();
        return unasked;
    }

    /// <inheritdoc />
    public async Task LookUpAsync(IReadOnlyList<InstalledMod> mods)
    {
        ArgumentNullException.ThrowIfNull(mods);
        try
        {
            var lookups = await _authorResolver.ResolveAllAsync(mods);
            foreach (var (mod, lookup) in mods.Zip(lookups))
            {
                Keep(mod.Folder, lookup);
            }
        }
        finally
        {
            // A folder that wasn't answered (the lookup failed as a whole) waits for the next lookup like a failed one.
            _failedAuthors.UnionWith(mods.Select(mod => mod.Folder).Where(folder => !_askedAuthors.Contains(folder)));
        }
    }

    /// <inheritdoc />
    public void ForgetFailures() => _failedAuthors.Clear();

    // The name the details panel shows (an answer, or the fallback of a failed lookup) is the one sorted by; only an
    // answer marks the folder as asked.
    private void Keep(string folder, ModAuthorLookup lookup)
    {
        if (lookup.Author is { Name: { } name } && !string.IsNullOrWhiteSpace(name))
        {
            _authors[folder] = name.Trim();
        }
        else
        {
            _authors.Remove(folder);
        }

        if (lookup.Status == ModAuthorLookupStatus.Answered)
        {
            _askedAuthors.Add(folder);
        }
    }
}