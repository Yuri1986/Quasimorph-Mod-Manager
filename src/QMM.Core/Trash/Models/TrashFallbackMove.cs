namespace QMM.Core.Trash.Models;

/// <summary>
/// Where <c>ITrashFallback.MoveToFallbackAsync</c> put an item.
/// </summary>
/// <param name="Path">The item's new absolute path under <c>&lt;AppData&gt;/trash</c>.</param>
/// <param name="Warning">
/// What the user should know, in plain words, when the item was copied in full but the original couldn't be deleted
/// (fully); otherwise <see langword="null" />.
/// </param>
public sealed record TrashFallbackMove(string Path, string? Warning);