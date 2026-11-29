namespace QMM.Core.Trash.Abstractions;

/// <summary>
/// The last resort when no system trash works: a folder under <c>&lt;AppData&gt;/trash</c>.
/// </summary>
public interface ITrashFallback
{
    /// <summary>
    /// Moves the existing folder or file at the absolute <paramref name="path" /> into a new
    /// <c>&lt;AppData&gt;/trash/&lt;timestamp&gt;</c> folder.
    /// </summary>
    /// <returns>The item's new absolute path.</returns>
    /// <exception cref="IOException">The item couldn't be moved.</exception>
    /// <exception cref="UnauthorizedAccessException">Access to the item or the trash folder was denied.</exception>
    string MoveToFallback(string path);
}