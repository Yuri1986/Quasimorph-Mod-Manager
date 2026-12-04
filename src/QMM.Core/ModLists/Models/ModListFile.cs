namespace QMM.Core.ModLists.Models;

/// <summary>
/// A mod list exported to a file to share it: <c>{ "format": "qmm-mod-list", "version": 1, "name": ..., "mods": [...] }</c>.
/// </summary>
/// <param name="Format">Always <see cref="FormatName" />.</param>
/// <param name="Version">The file version; this build reads and writes <see cref="CurrentVersion" />.</param>
/// <param name="Name">The list's name.</param>
/// <param name="Mods">The active mods in load order.</param>
public sealed record ModListFile(string Format, int Version, string Name, IReadOnlyList<ModListEntry> Mods)
{
    /// <summary>
    /// The value of <see cref="Format" />.
    /// </summary>
    public const string FormatName = "qmm-mod-list";

    /// <summary>
    /// The version this build writes.
    /// </summary>
    public const int CurrentVersion = 1;
}