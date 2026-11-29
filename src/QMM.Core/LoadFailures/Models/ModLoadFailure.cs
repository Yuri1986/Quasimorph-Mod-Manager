namespace QMM.Core.LoadFailures.Models;

/// <summary>
/// A mod the game failed to load, from a <c>Failed init mod in Mods\&lt;folder&gt;</c> line of <c>Player.log</c>.
/// </summary>
/// <param name="Folder">The mod's folder name, as the log spells it.</param>
/// <param name="Reason">The reason the log gives (its first line).</param>
public sealed record ModLoadFailure(string Folder, string Reason);