using QMM.Core.Trash.Models;

namespace QMM.Core.Trash.Abstractions;

/// <summary>
/// The last resort when no system trash works: a folder under <c>&lt;AppData&gt;/trash</c>.
/// </summary>
public interface ITrashFallback
{
    /// <summary>
    /// Moves the existing folder or file at the absolute <paramref name="path" /> into a new
    /// <c>&lt;AppData&gt;/trash/&lt;timestamp&gt;</c> folder, off the caller's thread. Across volumes the item is
    /// copied in full before the original is deleted; a cancelled or failed copy is removed again and leaves the original
    /// whole. Once the copy is complete the item counts as moved: when the original can't be deleted (fully), that is
    /// logged and named in the result's warning instead of failing the move.
    /// </summary>
    /// <returns>The item's new absolute path, and a warning when part of the original was left in place.</returns>
    /// <exception cref="IOException">The item couldn't be moved or copied; the original is whole.</exception>
    /// <exception cref="UnauthorizedAccessException">Access to the item or the trash folder was denied.</exception>
    /// <exception cref="OperationCanceledException">Cancelled before the original was deleted.</exception>
    Task<TrashFallbackMove> MoveToFallbackAsync(string path, CancellationToken cancellationToken);
}