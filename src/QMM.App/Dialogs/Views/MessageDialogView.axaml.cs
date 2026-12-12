using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace QMM.App.Dialogs.Views;

public partial class MessageDialogView : UserControl
{
    public MessageDialogView()
    {
        InitializeComponent();
    }

    /// <inheritdoc />
    /// <remarks>
    /// Gives the default button the focus, so a key that clicks the focused button (Enter, Space) answers what Enter
    /// stands for in the dialog. View wiring only.
    /// </remarks>
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        this.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => button.IsDefault)?.Focus();
    }
}