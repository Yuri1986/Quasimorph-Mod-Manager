namespace QMM.Core.Trash.Models;

/// <summary>
/// The outcome of a successful <c>ITrash.MoveToTrashAsync</c>.
/// </summary>
/// <param name="Destination">Where the item went.</param>
/// <param name="FallbackPath">
/// The item's new path when <paramref name="Destination" /> is <see cref="TrashDestination.FallbackFolder" />,
/// otherwise <see langword="null" />. Show it to the user.
/// </param>
/// <param name="SystemTrashFailures">Why each system trash that was tried failed, in the order they were tried.</param>
public sealed record TrashResult(
    TrashDestination Destination,
    string? FallbackPath,
    IReadOnlyList<string> SystemTrashFailures);