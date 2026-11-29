namespace QMM.Core.LoadOrder.Models;

/// <summary>
/// Where a moved mod goes relative to the mod it was dropped on.
/// </summary>
public enum LoadOrderPlacement
{
    /// <summary>
    /// Right before the anchor.
    /// </summary>
    Before,

    /// <summary>
    /// Right after the anchor.
    /// </summary>
    After,
}