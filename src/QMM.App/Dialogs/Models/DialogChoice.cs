namespace QMM.App.Dialogs.Models;

/// <summary>
/// One button of a choice dialog and the value it stands for.
/// </summary>
/// <typeparam name="TChoice">The type of the caller's choices, usually an enum.</typeparam>
/// <param name="Text">The button's text.</param>
/// <param name="Value">What clicking the button means.</param>
public sealed record DialogChoice<TChoice>(string Text, TChoice Value);