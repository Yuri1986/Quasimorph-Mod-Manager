namespace QMM.App.Dialogs.Models;

/// <summary>
/// What a message dialog is about, which sets its icon.
/// </summary>
public enum DialogKind
{
    /// <summary>
    /// An information message.
    /// </summary>
    Information,

    /// <summary>
    /// An error.
    /// </summary>
    Error,

    /// <summary>
    /// A question that needs confirmation.
    /// </summary>
    Question,
}