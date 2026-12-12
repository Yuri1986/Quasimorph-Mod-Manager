using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.Models;

namespace QMM.App.Dialogs.ViewModels;

/// <summary>
/// A message, error or confirmation with one or more buttons. Its result is the clicked button's position, counted
/// from 0 in the order the buttons were given, or <see langword="null" /> when the dialog was closed without a click.
/// </summary>
public sealed class MessageDialogViewModel : DialogViewModel<int?>
{
    /// <summary>
    /// Creates the dialog. <paramref name="defaultButton" /> names the default button (Enter, and the focus when the
    /// dialog opens), the first unless the caller says otherwise; when there are several, the last one is the cancel
    /// button (Escape).
    /// </summary>
    public MessageDialogViewModel(
        DialogKind kind,
        string title,
        string message,
        IReadOnlyList<string> buttons,
        DialogDefaultButton defaultButton = DialogDefaultButton.First)
    {
        ArgumentNullException.ThrowIfNull(buttons);
        if (buttons.Count == 0)
        {
            throw new ArgumentException("A dialog needs at least one button.", nameof(buttons));
        }

        var defaultIndex = defaultButton == DialogDefaultButton.Last ? buttons.Count - 1 : 0;
        Kind = kind;
        Title = title;
        Message = message;
        Buttons =
        [
            .. buttons.Select((text, index) => new DialogButtonViewModel(
                text,
                IsDefault: index == defaultIndex,
                IsCancel: buttons.Count > 1 && index == buttons.Count - 1,
                new RelayCommand(() => Close(index)),
                $"Dialog.Button{index + 1}")),
        ];
    }

    /// <inheritdoc />
    public override string Title { get; }

    /// <summary>
    /// What the dialog is about.
    /// </summary>
    public DialogKind Kind { get; }

    /// <summary>
    /// The text shown.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// The buttons, in the order shown.
    /// </summary>
    public IReadOnlyList<DialogButtonViewModel> Buttons { get; }

    /// <summary>
    /// Whether the error icon is shown.
    /// </summary>
    public bool IsError => Kind == DialogKind.Error;

    /// <summary>
    /// Whether the information icon is shown.
    /// </summary>
    public bool IsInformation => Kind == DialogKind.Information;

    /// <summary>
    /// Whether the question icon is shown.
    /// </summary>
    public bool IsQuestion => Kind == DialogKind.Question;
}