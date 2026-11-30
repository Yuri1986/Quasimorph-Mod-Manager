namespace QMM.Core.Installation.Models;

/// <summary>
/// How the install of one downloaded item ended, for the callers that report several items together (the download
/// queue and mod updates).
/// </summary>
public enum InstallOutcomeStatus
{
    /// <summary>
    /// The item's mods are installed and recorded in state.
    /// </summary>
    Installed,

    /// <summary>
    /// The user cancelled (the duplicate check, the file choice or the mod picker); nothing changed.
    /// </summary>
    Cancelled,

    /// <summary>
    /// The download or the install failed; the outcome carries the reason.
    /// </summary>
    Failed,
}