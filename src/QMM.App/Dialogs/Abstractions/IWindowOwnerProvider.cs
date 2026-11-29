using Avalonia.Controls;

namespace QMM.App.Dialogs.Abstractions;

/// <summary>
/// Finds the window that dialogs and pickers belong to.
/// </summary>
public interface IWindowOwnerProvider
{
    /// <summary>
    /// The active window, else the main window, or <see langword="null" /> when no window is open.
    /// </summary>
    Window? GetOwner();
}