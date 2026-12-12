namespace QMM.App.Library.Models;

/// <summary>
/// Where a row dragged in the Active list lands, next to the row under the pointer.
/// </summary>
public enum DropPlacement
{
    /// <summary>
    /// Nowhere: dropping there doesn't move the row.
    /// </summary>
    None,

    /// <summary>
    /// Before the row under the pointer (dragging up).
    /// </summary>
    Before,

    /// <summary>
    /// After the row under the pointer (dragging down).
    /// </summary>
    After,
}