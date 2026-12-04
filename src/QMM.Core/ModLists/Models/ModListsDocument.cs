namespace QMM.Core.ModLists.Models;

/// <summary>
/// The content of <c>&lt;AppData&gt;/modlists.json</c>.
/// </summary>
/// <param name="Current">The name of the list Save writes to, or <see langword="null" /> before the first one.</param>
/// <param name="Lists">The lists, in the order they were created.</param>
public sealed record ModListsDocument(string? Current, IReadOnlyList<ModList> Lists)
{
    /// <summary>
    /// No lists yet.
    /// </summary>
    public static ModListsDocument Empty { get; } = new(null, []);
}