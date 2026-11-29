namespace QMM.Core.Library.Models;

/// <summary>
/// The game's load order and disable list from <c>modprefs.json</c>, both as <c>UniqueModName</c> values.
/// </summary>
/// <param name="Order">The load order.</param>
/// <param name="Disabled">The mods the game doesn't load.</param>
public sealed record ModLoadOrder(IReadOnlyList<string> Order, IReadOnlyList<string> Disabled);