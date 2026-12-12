using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.Authors.Abstractions;

/// <summary>
/// Finds the authors of the mods of one source kind. <see cref="IModAuthorResolver" /> asks one per kind, in the order
/// they are registered; a mod no kind answers for gets its manifest's author.
/// </summary>
public interface IModSourceAuthorResolver
{
    /// <summary>
    /// The lookups of <paramref name="mods" />, in their order: <see langword="null" /> for a mod this kind doesn't answer
    /// for. A lookup without an author gets the manifest's author. Network problems never throw.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<IReadOnlyList<ModAuthorLookup?>> ResolveAllAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken);
}