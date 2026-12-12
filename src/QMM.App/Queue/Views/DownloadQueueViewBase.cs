using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

using QMM.App.Queue.ViewModels;

namespace QMM.App.Queue.Views;

/// <summary>
/// The code-behind both download queue views share (<see cref="DownloadQueueView" /> in the main window,
/// <see cref="DownloadQueueSideView" /> in the Workshop browser): it only wires a double-click on an entry to
/// <see cref="DownloadQueueViewModel.OpenPageCommand" /> with that entry; a double-click beside the entries does nothing.
/// </summary>
public abstract class DownloadQueueViewBase : UserControl
{
    /// <summary>
    /// Opens an entry's page when it is double-clicked in <paramref name="queueList" />.
    /// </summary>
    protected void OpenPageOnDoubleTap(ListBox queueList)
    {
        ArgumentNullException.ThrowIfNull(queueList);
        queueList.DoubleTapped += OnDoubleTapped;
    }

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is DownloadQueueViewModel viewModel
            && (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext is QueueEntryViewModel entry
            && viewModel.OpenPageCommand.CanExecute(entry))
        {
            viewModel.OpenPageCommand.Execute(entry);
        }
    }
}