namespace QMM.Core.Installation.Models;

/// <summary>
/// How an install ended without an error.
/// </summary>
public enum ModInstallStatus
{
    /// <summary>
    /// The mod is in its folder and recorded in state.
    /// </summary>
    Installed,

    /// <summary>
    /// The user cancelled the duplicate check; nothing changed.
    /// </summary>
    Cancelled,
}