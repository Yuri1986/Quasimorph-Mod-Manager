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
        Opened += (_, _) => (DataContext as WorkshopBrowserViewModel)?.Open();
        Closed += (_, _) => (DataContext as WorkshopBrowserViewModel)?.Close();
    }

    /// <summary>
    /// The shared download queue panel's view model, shown on the right.
    /// </summary>
    public DownloadQueueViewModel? Queue
    {
        get => QueuePanel.DataContext as DownloadQueueViewModel;
        set => QueuePanel.DataContext = value;
    }
}