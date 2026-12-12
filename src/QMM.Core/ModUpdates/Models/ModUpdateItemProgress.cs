namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// A change of stage of one item of an update run: a Workshop item, or a GitHub repository (whose mods update
/// together).
/// </summary>
/// <param name="Key">Names the item within the run: <c>workshop:&lt;id&gt;</c> or <c>github:&lt;owner&gt;/&lt;repo&gt;</c>
/// (with <c>/prerelease</c> appended for mods that take pre-releases).</param>
/// <param name="Title">The title shown.</param>
/// <param name="Kind">Whether the item is a Workshop item or a GitHub repository.</param>
/// <param name="Stage">The new stage.</param>
/// <param name="Error">Why it failed, for <see cref="ModUpdateItemStage.Failed" />.</param>
public sealed record ModUpdateItemProgress(
    string Key,
    string Title,
    ModUpdateItemKind Kind,
    ModUpdateItemStage Stage,
    string? Error = null);