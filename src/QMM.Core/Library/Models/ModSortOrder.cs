namespace QMM.Core.Library.Models;

/// <summary>
/// How the Inactive list is sorted (issue #177). Mods without a value for <paramref name="Key" /> come last in either
/// direction, and ties are broken by name.
/// </summary>
/// <param name="Key">What the list is sorted by.</param>
/// <param name="Direction">Which way.</param>
public sealed record ModSortOrder(ModSortKey Key, SortDirection Direction)
{
    /// <summary>
    /// The order used while none is saved: by name, A to Z.
    /// </summary>
    public static readonly ModSortOrder Default = new(ModSortKey.Name, SortDirection.Ascending);
}