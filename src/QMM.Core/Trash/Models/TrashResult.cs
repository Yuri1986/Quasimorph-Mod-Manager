namespace QMM.Core.Trash.Models;

/// <summary>
/// The outcome of a successful <c>ITrash.MoveToTrashAsync</c>.
/// </summary>
/// <param name="Destination">Where the item went.</param>
/// <param name="FallbackPath">
/// The item's new path when <paramref name="Destination" /> is <see cref="TrashDestination.FallbackFolder" />,
/// otherwise <see langword="null" />. Show it to the user.
/// </param>
/// <param name="Warning">
/// What the user should know, in plain words, when the fallback copied the item in full but couldn't delete the
/// original (fully), so part of it is still in place; otherwise <see langword="null" />. Show it to the user.
/// </param>
public sealed record TrashResult(
    TrashDestination Destination,
    string? FallbackPath,
    string? Warning);