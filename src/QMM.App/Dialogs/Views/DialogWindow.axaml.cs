using Avalonia;
using Avalonia.Controls;

namespace QMM.App.Dialogs.Views;

/// <summary>
/// The window that hosts a dialog's view. <c>AvaloniaDialogService</c> sets its content and title. The window sizes to
/// its view, and shrinks the view to the screen's working area when the screen is too small for it.
/// </summary>
public partial class DialogWindow : Window
{
    public DialogWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Limits the view to <paramref name="available" /> (the client area the screen leaves, in device-independent
    /// pixels): a view with a fixed size larger than that is made smaller, and its own scroll viewers take over.
    /// </summary>
    /// <remarks>
    /// Presentation geometry only, with no logic worth a view model, so it stays in the code-behind (review PA-D8).
    /// </remarks>
    public void FitInto(Size available)
    {
        MaxWidth = Math.Max(MinWidth, available.Width);
        MaxHeight = Math.Max(MinHeight, available.Height);
        if (Content is not Control view)
        {
            return;
        }

        if (!double.IsNaN(view.Width) && view.Width > MaxWidth)
        {
            view.Width = MaxWidth;
        }

        if (!double.IsNaN(view.Height) && view.Height > MaxHeight)
        {
            view.Height = MaxHeight;
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Fits the window to the screen it opened on: presentation geometry only, with no logic worth a view model, so it
    /// stays in the code-behind (review PA-D8).
    /// </remarks>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        if (Screens.ScreenFromWindow(this) is not { } screen)
        {
            return;
        }

        var scaling = screen.Scaling;
        var area = screen.WorkingArea;
        var frame = FrameSize ?? ClientSize;
        var chrome = new Size(Math.Max(0, frame.Width - ClientSize.Width), Math.Max(0, frame.Height - ClientSize.Height));
        var available = new Size(area.Width / scaling - chrome.Width, area.Height / scaling - chrome.Height);
        if (ClientSize.Width <= available.Width && ClientSize.Height <= available.Height)
        {
            return;
        }

        FitInto(available);
        var width = (Math.Min(ClientSize.Width, MaxWidth) + chrome.Width) * scaling;
        var height = (Math.Min(ClientSize.Height, MaxHeight) + chrome.Height) * scaling;
        Position = new PixelPoint(
            area.X + Math.Max(0, (int)((area.Width - width) / 2)),
            area.Y + Math.Max(0, (int)((area.Height - height) / 2)));
    }
}