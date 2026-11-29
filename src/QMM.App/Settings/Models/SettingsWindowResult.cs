namespace QMM.App.Settings.Models;

/// <summary>
/// How the Settings window was closed.
/// </summary>
public enum SettingsWindowResult
{
    /// <summary>
    /// Closed without saving.
    /// </summary>
    Closed,

    /// <summary>
    /// The changes were saved.
    /// </summary>
    Saved,

    /// <summary>
    /// The changes were saved and the first-run wizard should open.
    /// </summary>
    RunWizard,
}