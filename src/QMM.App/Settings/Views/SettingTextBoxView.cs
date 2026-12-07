using Avalonia.Controls;
using Avalonia.Input;

using QMM.App.Settings.ViewModels;

namespace QMM.App.Settings.Views;

/// <summary>
/// The base of a setting view with a text box (<c>TextSettingView</c>, <c>FolderSettingView</c>): leaving the box or
/// pressing Enter in it ends the edit. The view's XAML hooks the box's <c>LostFocus</c> and <c>KeyDown</c> to the
/// handlers here.
/// </summary>
public abstract class SettingTextBoxView : UserControl
{
    // Leaving the box ends the edit, so its value is validated at once instead of when typing pauses.
    protected void OnTextLostFocus(object? sender, FocusChangedEventArgs e) => (DataContext as SettingEditorViewModel)?.CommitEdit();

    // Enter ends the edit too, before the key bubbles up to the window's default button (Save), so the button is
    // already enabled or disabled for the value just typed. The key is left unhandled for that button.
    protected void OnTextKeyDown(object? sender, KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Key == Key.Enter)
        {
            (DataContext as SettingEditorViewModel)?.CommitEdit();
        }
    }
}