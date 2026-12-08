namespace QMM.Core.Library.Models;

/// <summary>
/// The fields QMM uses from a mod's <c>modmanifest.json</c>. Other fields (<c>SteamTags</c>,
/// <c>RoomPresetNamespaceSlot</c>, ...) are ignored, so an unexpected value there never makes a manifest invalid.
/// </summary>
/// <param name="UniqueModName">The mod's identity across sources; <c>modprefs.json</c> lists mods by it.</param>
/// <param name="Assemblies">The assemblies the game loads, as listed.</param>
/// <param name="Dependencies">Other mods' <c>UniqueModName</c> values (not Workshop IDs), blanks removed.</param>
/// <param name="Author">The optional <c>Author</c> field (not part of the game's format, so most mods lack it), trimmed;
/// <see langword="null" /> when missing or blank.</param>
/// <param name="AuthorUrl">The optional <c>AuthorUrl</c> field, only when it is an absolute <c>http</c> or <c>https</c>
/// address; <see langword="null" /> otherwise.</param>
public sealed record ModManifest(
    string UniqueModName,
    IReadOnlyList<string> Assemblies,
    IReadOnlyList<string> Dependencies,
    string? Author = null,
    Uri? AuthorUrl = null);