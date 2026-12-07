namespace QMM.App.Queue.Views;

/// <summary>
/// The download queue panel of the main window. The code-behind only wires a double-click on an entry
/// (<see cref="DownloadQueueViewBase" />).
/// </summary>
public partial class DownloadQueueView : DownloadQueueViewBase
{
    public DownloadQueueView()
    {
        InitializeComponent();
        OpenPageOnDoubleTap(QueueList);
    }
}