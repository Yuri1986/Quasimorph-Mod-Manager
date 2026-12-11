namespace QMM.App.ModLists.Models;

/// <summary>
/// The answer to "Apply your changes first?", asked before another mod list replaces the Active list while it has
/// changes that aren't applied to the game yet (issue #174).
/// </summary>
public enum ListSwitchChoice
{
    /// <summary>
    /// Apply the changes to the game and the current list, then switch.
    /// </summary>
    ApplyAndSwitch,

    /// <summary>
    /// Drop the changes and switch.
    /// </summary>
    DiscardAndSwitch,

    /// <summary>
    /// Keep the changes and don't switch.
    /// </summary>
    Cancel,
}