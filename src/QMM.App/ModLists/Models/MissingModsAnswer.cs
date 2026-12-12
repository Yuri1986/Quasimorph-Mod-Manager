using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.Models;

/// <summary>
/// What the user chose in the missing-mods offer, and the entries it showed.
/// </summary>
/// <param name="Choice">The user's choice.</param>
/// <param name="Missing">The list's entries the offer showed as not installed (none when nothing was missing).</param>
public sealed record MissingModsAnswer(MissingModsChoice Choice, IReadOnlyList<ModListEntry> Missing);