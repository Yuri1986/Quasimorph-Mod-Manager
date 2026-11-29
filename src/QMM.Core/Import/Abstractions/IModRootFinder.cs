using QMM.Core.Import.Models;

namespace QMM.Core.Import.Abstractions;

/// <summary>
/// Finds the mods inside an extracted archive or a copied folder (spec "From archive", "Find mods inside").
/// </summary>
public interface IModRootFinder
{
    /// <summary>
    /// Returns every folder under <paramref name="folder" /> (itself included) that holds <c>modmanifest.json</c>
    /// (case-insensitive), at any depth, without looking inside a folder already found. Each manifest is read; an
    /// invalid one is returned with its error. Sorted by relative path.
    /// </summary>
    Task<IReadOnlyList<FoundModRoot>> FindAsync(string folder, CancellationToken cancellationToken = default);
}