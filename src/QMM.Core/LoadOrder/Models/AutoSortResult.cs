using QMM.Core.Library.Models;

namespace QMM.Core.LoadOrder.Models;

/// <summary>
/// What auto-sort did to <c>modprefs.json</c>.
/// </summary>
/// <param name="LoadOrder">The load order now in the file; <see langword="null" /> when the game data folder isn't set.</param>
/// <param name="Cycles">The dependency circles that stopped the sort; nothing was written then.</param>
/// <param name="Changed">Whether the order changed.</param>
public sealed record AutoSortResult(ModLoadOrder? LoadOrder, IReadOnlyList<DependencyCycle> Cycles, bool Changed);