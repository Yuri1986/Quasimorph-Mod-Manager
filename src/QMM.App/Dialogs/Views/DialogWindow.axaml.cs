using Avalonia.Controls;

namespace QMM.App.Dialogs.Views;

/// <summary>
/// The window that hosts a dialog's view. <c>AvaloniaDialogService</c> sets its content and title.
/// </summary>
public partial class DialogWindow : Window
{
    public DialogWindow()
    {
        InitializeComponent();
    }
}