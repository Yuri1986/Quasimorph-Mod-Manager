namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// One tile of the update dialog: a Workshop item or a GitHub update group.
/// </summary>
/// <param name="Key">Identifies the tile: the Workshop item's or the update group's key.</param>
/// <param name="Title">The title shown on the tile.</param>
/// <param name="Kind">The kind of source.</param>
public sealed record ModUpdateItem(string Key, string Title, ModUpdateItemKind Kind);