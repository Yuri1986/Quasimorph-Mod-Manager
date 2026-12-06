namespace QMM.App.Dialogs.Models;

/// <summary>
/// Texts shared by many dialogs: the common buttons and the blank line that separates paragraphs.
/// </summary>
public static class DialogTexts
{
    /// <summary>
    /// The button of an information message.
    /// </summary>
    public const string OkButton = "OK";

    /// <summary>
    /// The button that only closes an error.
    /// </summary>
    public const string CloseButton = "Close";

    /// <summary>
    /// The blank line between two paragraphs of a dialog's message.
    /// </summary>
    public static readonly string Paragraph = Environment.NewLine + Environment.NewLine;
}