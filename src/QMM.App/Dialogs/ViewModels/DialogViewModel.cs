using CommunityToolkit.Mvvm.ComponentModel;

namespace QMM.App.Dialogs.ViewModels;

/// <summary>
/// Base class for a modal dialog's view model that ends with a result of type <typeparamref name="TResult" />.
/// </summary>
public abstract class DialogViewModel<TResult> : ObservableObject
{
    /// <summary>
    /// Raised when the view model has a result and the dialog should close.
    /// </summary>
    public event EventHandler? CloseRequested;

    /// <summary>
    /// The dialog window's title.
    /// </summary>
    public abstract string Title { get; }

    /// <summary>
    /// The result set by <see cref="Close" />, or <see langword="default" /> while the dialog is open or when it was
    /// closed without one.
    /// </summary>
    public TResult? Result { get; private set; }

    /// <summary>
    /// Sets <see cref="Result" /> and asks the dialog to close.
    /// </summary>
    protected void Close(TResult? result)
    {
        Result = result;
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}