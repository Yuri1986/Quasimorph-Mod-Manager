namespace QMM.Core.Library.Models;

/// <summary>
/// The fields QMM uses from a mod's <c>modmanifest.json</c>. Other fields (<c>SteamTags</c>,
/// <c>RoomPresetNamespaceSlot</c>, ...) are ignored, so an unexpected value there never makes a manifest invalid.
/// </summary>
/// <param name="UniqueModName">The mod's identity across sources; <c>modprefs.json</c> lists mods by it.</param>
/// <param name="Assemblies">The assemblies the game loads, as listed.</param>
/// <param name="Dependencies">Other mods' <c>UniqueModName</c> values (not Workshop IDs), blanks removed.</param>
public sealed record ModManifest(
    string UniqueModName,
    IReadOnlyList<string> Assemblies,
    IReadOnlyList<string> Dependencies);