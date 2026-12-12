using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.Authors.Abstractions;

/// <summary>
/// Finds who made an installed mod (spec: "Library view", details panel). Workshop mods: the item's creator from the
/// Steam Web API and the persona name from their public Steam profile. GitHub mods: the repository owner. Archive and
/// manual mods: the manifest's optional <c>Author</c> and <c>AuthorUrl</c>.
/// </summary>
public interface IModAuthorResolver
{
    /// <summary>
    /// The author of <paramref name="mod" /> (<see langword="null" /> when it is unknown), and whether that is the answer.
    /// Network problems never throw: a Workshop mod whose creator can't be read falls back to its manifest's author,
    /// like an archive, and one whose profile name can't be read gets the profile without a name; both come back
    /// <see cref="ModAuthorLookupStatus.Failed" />.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<ModAuthorLookup> ResolveAsync(InstalledMod mod, CancellationToken cancellationToken = default);

    /// <summary>
    /// The authors of <paramref name="mods" />, in their order, as <see cref="ResolveAsync" /> finds them, but with the
    /// details of all their Workshop items not known yet asked together (one call per batch of
    /// <see cref="WorkshopApi.Models.WorkshopApiOptions.MaxBatchSize" /> items) and one profile read per creator (a few at
    /// a time).
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<IReadOnlyList<ModAuthorLookup>> ResolveAllAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default);
}