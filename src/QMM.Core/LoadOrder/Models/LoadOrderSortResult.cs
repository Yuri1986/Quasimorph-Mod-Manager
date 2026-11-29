namespace QMM.Core.LoadOrder.Models;

/// <summary>
/// The result of auto-sort.
/// </summary>
/// <param name="Order">The sorted load order, or the input order unchanged when there are cycles.</param>
/// <param name="Cycles">The dependency circles that stopped the sort; empty when it succeeded.</param>
public sealed record LoadOrderSortResult(IReadOnlyList<string> Order, IReadOnlyList<DependencyCycle> Cycles)
{
    /// <summary>
    /// Whether cycles stopped the sort.
    /// </summary>
    public bool HasCycles => Cycles.Count > 0;
}