using Avalonia.Controls;

using QMM.App.Queue.ViewModels;
using QMM.App.WorkshopBrowser.ViewModels;

namespace QMM.App.WorkshopBrowser.Views;

/// <summary>
/// The Workshop browser window. The code-behind only tells the view model when the window opens and closes (it owns
/// the web view for that time) and hands the docked queue panel its view model.
/// </summary>
public partial class WorkshopBrowserWindow : Window
{
    public WorkshopBrowserWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// The shared download queue panel's view model, shown on the right.
    /// </summary>
    public DownloadQueueViewModel? Queue
    {
        get => QueuePanel.DataContext as DownloadQueueViewModel;
        set => QueuePanel.DataContext = value;
    }

    /// <inheritdoc />
    protected override void OnOpened(EventArgs e)
    {
        // Before base raises Opened (and Closed below), so the view model still hears first, as when it subscribed in
        // the constructor.
        (DataContext as WorkshopBrowserViewModel)?.Open();
        base.OnOpened(e);
    }

    /// <inheritdoc />
    protected override void OnClosed(EventArgs e)
    {
        (DataContext as WorkshopBrowserViewModel)?.Close();
        base.OnClosed(e);
    }
}