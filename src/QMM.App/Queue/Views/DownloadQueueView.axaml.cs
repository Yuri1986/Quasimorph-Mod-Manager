using Avalonia.Controls;
using Avalonia.Input;

using QMM.App.Queue.ViewModels;

namespace QMM.App.Queue.Views;

/// <summary>
/// The download queue panel. The code-behind only wires a double-click on an entry to
/// <see cref="DownloadQueueViewModel.OpenPageCommand" />.
/// </summary>
public partial class DownloadQueueView : UserControl
{
    public DownloadQueueView()
    {
        InitializeComponent();
        QueueList.DoubleTapped += OnDoubleTapped;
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