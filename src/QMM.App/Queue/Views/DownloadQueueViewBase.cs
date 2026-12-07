using Avalonia.Controls;
using Avalonia.Input;

using QMM.App.Queue.ViewModels;

namespace QMM.App.Queue.Views;

/// <summary>
/// The code-behind both download queue views share (<see cref="DownloadQueueView" /> in the main window,
/// <see cref="DownloadQueueSideView" /> in the Workshop browser): it only wires a double-click on an entry to
/// <see cref="DownloadQueueViewModel.OpenPageCommand" />.
/// </summary>
public abstract class DownloadQueueViewBase : UserControl
{
    /// <summary>
    /// Opens the selected entry's page when <paramref name="queueList" /> is double-clicked.
    /// </summary>
    protected void OpenPageOnDoubleTap(ListBox queueList)
    {
        ArgumentNullException.ThrowIfNull(queueList);
        queueList.DoubleTapped += OnDoubleTapped;
    }

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is DownloadQueueViewModel viewModel && viewModel.SelectedEntry is { } entry
            && viewModel.OpenPageCommand.CanExecute(entry))
        {
            viewModel.OpenPageCommand.Execute(entry);
        }
    }
}