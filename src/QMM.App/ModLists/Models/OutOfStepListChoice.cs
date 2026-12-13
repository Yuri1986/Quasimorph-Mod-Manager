namespace QMM.App.ModLists.Models;

/// <summary>
/// The answer to "Save the Active list first?", asked before a mod list replaces the Active list while the mods active
/// in the game aren't the ones the current list holds, and nothing is staged.
/// </summary>
public enum OutOfStepListChoice
{
    /// <summary>
    /// Store the mods active in the game in the current list; then switch, unless the next list is the current one.
    /// </summary>
    SaveToList,

    /// <summary>
    /// Leave the current list as it is and load the next list.
    /// </summary>
    LoadWithoutSaving,

    /// <summary>
    /// Change nothing.
    /// </summary>
    Cancel,
}