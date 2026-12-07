namespace QMM.App.Shell.Models;

/// <summary>
/// The answer to "Save changes before launching?".
/// </summary>
public enum LaunchPromptChoice
{
    /// <summary>
    /// Save the staged changes, then launch.
    /// </summary>
    SaveAndLaunch,

    /// <summary>
    /// Launch with the saved load order and keep the changes staged.
    /// </summary>
    LaunchWithoutSaving,

    /// <summary>
    /// Launch nothing.
    /// </summary>
    Cancel,
}