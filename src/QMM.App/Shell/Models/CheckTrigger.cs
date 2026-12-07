namespace QMM.App.Shell.Models;

/// <summary>
/// Who started an update check, which sets how its failures are reported.
/// </summary>
public enum CheckTrigger
{
    /// <summary>
    /// The automatic check at startup: failures are quiet, a status-bar note (the details are logged).
    /// </summary>
    Startup,

    /// <summary>
    /// A menu command: failures and "nothing new" show a dialog.
    /// </summary>
    Menu,
}