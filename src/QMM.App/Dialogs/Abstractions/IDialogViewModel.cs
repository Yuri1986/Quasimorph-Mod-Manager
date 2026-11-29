namespace QMM.App.Dialogs.Abstractions;

/// <summary>
/// A view model shown in a modal dialog window by <see cref="IDialogService" />.
/// </summary>
public interface IDialogViewModel
{
    /// <summary>
    /// The dialog window's title.
    /// </summary>
    string Title { get; }

    /// <summary>
    /// Raised when the view model has a result and the dialog should close.
    /// </summary>
    event EventHandler? CloseRequested;
}