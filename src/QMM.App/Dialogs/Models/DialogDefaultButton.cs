namespace QMM.App.Dialogs.Models;

/// <summary>
/// Which button of a message or choice dialog is the default: the one Enter clicks and the one that has the focus
/// when the dialog opens.
/// </summary>
public enum DialogDefaultButton
{
    /// <summary>
    /// The first button, as in most dialogs.
    /// </summary>
    First,

    /// <summary>
    /// The last button, which is also the one closing the dialog stands for: for a dialog whose first choice changes
    /// something and whose last only acknowledges it (the missing-mods notice's "Remove from list" / "OK").
    /// </summary>
    Last,
}