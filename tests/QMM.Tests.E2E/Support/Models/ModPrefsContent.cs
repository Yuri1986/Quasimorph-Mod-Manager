namespace QMM.Tests.E2E.Support.Models;

/// <summary>
/// What the fake game data folder's <c>modprefs.json</c> holds.
/// </summary>
/// <param name="Order">The load order, as UniqueModName values.</param>
/// <param name="Disabled">The disabled mods, as UniqueModName values.</param>
public sealed record ModPrefsContent(IReadOnlyList<string> Order, IReadOnlyList<string> Disabled);