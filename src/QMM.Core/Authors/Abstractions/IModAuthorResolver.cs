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
    /// The author of <paramref name="mod" />, or <see langword="null" /> when it is unknown. Network problems never
    /// throw: a Workshop mod whose creator can't be read falls back to its manifest's author, like an archive.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<ModAuthor?> ResolveAsync(InstalledMod mod, CancellationToken cancellationToken = default);
}