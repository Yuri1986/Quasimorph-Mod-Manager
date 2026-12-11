namespace QMM.App.Shell.Models;

/// <summary>
/// The answer to "Apply changes before launching?".
/// </summary>
public enum LaunchPromptChoice
{
    /// <summary>
    /// Apply the staged changes, then launch.
    /// </summary>
    SaveAndLaunch,

    /// <summary>
    /// Launch with the applied load order and keep the changes staged.
    /// </summary>
    LaunchWithoutSaving,

    /// <summary>
    /// Launch nothing.
    /// </summary>
    Cancel,
}