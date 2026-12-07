using Avalonia.Controls;
using Avalonia.Input;

using QMM.App.Settings.ViewModels;

namespace QMM.App.Settings.Views;

/// <summary>
/// The view of <c>FolderSettingViewModel</c>.
/// </summary>
public partial class FolderSettingView : UserControl
{
    /// <summary>
    /// Creates the view.
    /// </summary>
    public FolderSettingView()
    {
        InitializeComponent();
    }

    // Leaving the box ends the edit, so its value is validated at once instead of when typing pauses.
    private void OnTextLostFocus(object? sender, FocusChangedEventArgs e) => (DataContext as SettingEditorViewModel)?.CommitEdit();

    // Enter ends the edit too, before the key bubbles up to the window's default button (Save), so the button is
    // already enabled or disabled for the value just typed. The key is left unhandled for that button.
    private void OnTextKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            (DataContext as SettingEditorViewModel)?.CommitEdit();
        }
    }
}