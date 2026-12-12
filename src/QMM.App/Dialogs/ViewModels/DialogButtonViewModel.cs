using System.Windows.Input;

namespace QMM.App.Dialogs.ViewModels;

/// <summary>
/// One button of a <see cref="MessageDialogViewModel" />.
/// </summary>
/// <param name="Text">The button's text.</param>
/// <param name="IsDefault">Whether Enter clicks it; it also has the focus when the dialog opens.</param>
/// <param name="IsCancel">Whether Escape clicks it.</param>
/// <param name="Command">Closes the dialog with the button's position as its result.</param>
/// <param name="AutomationId">The button's automation id.</param>
public sealed record DialogButtonViewModel(
    string Text,
    bool IsDefault,
    bool IsCancel,
    ICommand Command,
    string AutomationId);