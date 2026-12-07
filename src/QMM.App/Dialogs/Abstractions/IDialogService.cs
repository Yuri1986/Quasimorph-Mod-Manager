using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;

namespace QMM.App.Dialogs.Abstractions;

/// <summary>
/// Shows modal dialogs over the active window. View models use it so tests can assert dialogs instead of showing them.
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// Shows an information message with an OK button.
    /// </summary>
    Task ShowMessageAsync(string title, string message);

    /// <summary>
    /// Shows an error with a single Close button.
    /// </summary>
    Task ShowErrorAsync(string title, string message);

    /// <summary>
    /// Shows a message with one button per choice, the first being the default and the last the cancel button.
    /// </summary>
    /// <returns>
    /// The clicked button's value, or the last (cancel) choice's value when the dialog was closed without a click.
    /// </returns>
    Task<TChoice> ChooseAsync<TChoice>(
        DialogKind kind,
        string title,
        string message,
        IReadOnlyList<DialogChoice<TChoice>> choices);

    /// <summary>
    /// Asks the user to confirm an action.
    /// </summary>
    /// <returns><see langword="true" /> only when <paramref name="confirmButton" /> was clicked.</returns>
    Task<bool> ConfirmAsync(string title, string message, string confirmButton, string cancelButton);

    /// <summary>
    /// Shows a custom dialog whose view is registered for the view model's type.
    /// </summary>
    /// <returns>The view model's result, or <see langword="default" /> when the dialog was closed without one.</returns>
    Task<TResult?> ShowDialogAsync<TResult>(DialogViewModel<TResult> viewModel);
}