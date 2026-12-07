namespace QMM.App.Queue.Views;

/// <summary>
/// The download queue docked in the Workshop browser. The code-behind only wires a double-click on an entry
/// (<see cref="DownloadQueueViewBase" />).
/// </summary>
public partial class DownloadQueueSideView : DownloadQueueViewBase
{
    public DownloadQueueSideView()
    {
        InitializeComponent();
        OpenPageOnDoubleTap(QueueList);
    }
}