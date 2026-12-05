using Avalonia.Controls;
using Avalonia.Interactivity;

namespace QMM.App.ModLists.Views;

public partial class ModListMenuView : UserControl
{
    public ModListMenuView()
    {
        InitializeComponent();
        AddHandler(Button.ClickEvent, OnItemClicked);
    }

    /// <summary>
    /// Raised when any item was clicked, so the flyout that hosts the menu can close.
    /// </summary>
    public event EventHandler? ItemInvoked;

    private void OnItemClicked(object? sender, RoutedEventArgs e) => ItemInvoked?.Invoke(this, EventArgs.Empty);
}