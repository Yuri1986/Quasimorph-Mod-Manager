namespace QMM.Core.Library.Models;

/// <summary>
/// What QMM remembers about one installed mod (spec Rule 1), keyed by its folder name in <c>state.json</c>.
/// </summary>
/// <param name="Folder">The mod's folder name under the mods folder (a name, not a path).</param>
/// <param name="Title">The title shown in the library.</param>
/// <param name="UniqueModName">The manifest's <c>UniqueModName</c> at install time.</param>
/// <param name="Source">Where the mod came from.</param>
/// <param name="TimeUpdated">The Workshop item's <c>time_updated</c> at install; <see langword="null" /> means an unknown baseline.</param>
/// <param name="InstalledAt">When QMM installed or adopted the mod (UTC).</param>
public sealed record ModStateEntry(
    string Folder,
    string Title,
    string UniqueModName,
    ModSource Source,
    DateTimeOffset? TimeUpdated,
    DateTimeOffset InstalledAt);