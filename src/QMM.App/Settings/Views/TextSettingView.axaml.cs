using Avalonia.Controls;
using Avalonia.Input;

using QMM.App.Settings.ViewModels;

namespace QMM.App.Settings.Views;

/// <summary>
/// The view of <c>TextSettingViewModel</c>.
/// </summary>
public partial class TextSettingView : UserControl
{
    /// <summary>
    /// Creates the view.
    /// </summary>
    public TextSettingView()
    {
        InitializeComponent();
    }

    // Leaving the box ends the edit, so its value is validated at once instead of when typing pauses.
    private void OnTextLostFocus(object? sender, FocusChangedEventArgs e) => (DataContext as SettingEditorViewModel)?.CommitEdit();
}