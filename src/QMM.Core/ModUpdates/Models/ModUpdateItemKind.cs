namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// What one item of an update run is.
/// </summary>
public enum ModUpdateItemKind
{
    /// <summary>
    /// A Workshop item.
    /// </summary>
    Workshop,

    /// <summary>
    /// A GitHub repository (an update group: its mods update together).
    /// </summary>
    GitHub,
}