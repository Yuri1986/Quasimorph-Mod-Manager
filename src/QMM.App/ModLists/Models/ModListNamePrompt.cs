namespace QMM.App.ModLists.Models;

/// <summary>
/// The texts of the dialog that asks for a mod list's name.
/// </summary>
/// <param name="Title">The window title.</param>
/// <param name="Heading">The dialog's heading.</param>
/// <param name="Explanation">The note under the name box.</param>
/// <param name="ConfirmText">The text of the button that accepts the name.</param>
public sealed record ModListNamePrompt(string Title, string Heading, string Explanation, string ConfirmText);