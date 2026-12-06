namespace QMM.Core.SelfRemoval.Models;

/// <summary>
/// How "Remove QMM from this computer" removes the running copy.
/// </summary>
public enum QmmRemovalKind
{
    /// <summary>
    /// Nothing was installed (the Windows portable zip): the user deletes the folder.
    /// </summary>
    NotInstalled,

    /// <summary>
    /// QMM's Windows installer installed the copy: its uninstaller removes it and asks about the data.
    /// </summary>
    Uninstaller,

    /// <summary>
    /// QMM removes its own desktop entries and, if asked, its data and the AppImage (Linux).
    /// </summary>
    InApp,
}