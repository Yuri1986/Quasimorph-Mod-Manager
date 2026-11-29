using QMM.Core.Trash.Exceptions;
using QMM.Core.Trash.Models;

namespace QMM.Core.Trash.Abstractions;

/// <summary>
/// Sends a folder or file to the trash. Never deletes permanently: when the system trash fails, the item is moved to
/// <c>&lt;AppData&gt;/trash/&lt;timestamp&gt;</c> instead.
/// </summary>
public interface ITrash
{
    /// <summary>
    /// Moves <paramref name="path" /> to the system trash, or to the fallback folder when that fails.
    /// </summary>
    /// <param name="path">An existing folder or file.</param>
    /// <param name="cancellationToken">Checked between steps; a step that has started runs to its end.</param>
    /// <returns>Where the item went, and why the system trash failed if it did.</returns>
    /// <exception cref="FileNotFoundException">Nothing exists at <paramref name="path" />.</exception>
    /// <exception cref="TrashFailedException">Both the system trash and the fallback failed.</exception>
    Task<TrashResult> MoveToTrashAsync(string path, CancellationToken cancellationToken);
}