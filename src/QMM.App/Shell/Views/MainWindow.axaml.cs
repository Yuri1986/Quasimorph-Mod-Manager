using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

using QMM.App.Shell.ViewModels;

namespace QMM.App.Shell.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);
        // After the clicked item's command ran: hiding first would unbind the item from its view model.
        ModListMenu.ItemInvoked += (_, _) => Dispatcher.UIThread.Post(() => ModListButton.Flyout?.Hide());
        Opened += OnOpened;
        AddHandler(Thumb.DragCompletedEvent, OnSplitterDragCompleted);
    }

    private ColumnDefinition DetailsColumn => MainContent.ColumnDefinitions[0];

    private ColumnDefinition ListsColumn => MainContent.ColumnDefinitions[2];

    // Wiring only: the saved pane sizes become star widths, and a finished splitter drag hands the widths back. The
    // share-to-GridLength conversion is presentation geometry with no logic worth a view model, so it stays here
    // (review PA-D8).
    private async void OnOpened(object? sender, EventArgs e)
    {
        if (DataContext is not MainWindowViewModel { Panes: var panes })
        {
            return;
        }

        await panes.LoadAsync();
        DetailsColumn.Width = new GridLength(panes.DetailsShare, GridUnitType.Star);
        ListsColumn.Width = new GridLength(1 - panes.DetailsShare, GridUnitType.Star);
        Lists.InactiveColumn.Width = new GridLength(panes.InactiveShare, GridUnitType.Star);
        Lists.ActiveColumn.Width = new GridLength(1 - panes.InactiveShare, GridUnitType.Star);
    }

    private async void OnSplitterDragCompleted(object? sender, VectorEventArgs e)
    {
        if (e.Source is GridSplitter && DataContext is MainWindowViewModel { Panes: var panes })
        {
            await panes.RememberAsync(
                DetailsColumn.ActualWidth,
                ListsColumn.ActualWidth,
                Lists.InactiveColumn.ActualWidth,
                Lists.ActiveColumn.ActualWidth);
        }
    }

    // Wiring only: dropped files and folders go to the import view model as local paths.
    private void OnDragOver(object? sender, DragEventArgs e) =>
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;

    private void OnDrop(object? sender, DragEventArgs e)
    {
        IReadOnlyList<string> paths = [.. (e.DataTransfer.TryGetFiles() ?? []).Select(item => item.TryGetLocalPath()).OfType<string>()];
        if (paths.Count > 0 && DataContext is MainWindowViewModel viewModel
            && viewModel.Import.ImportDroppedCommand.CanExecute(paths))
        {
            viewModel.Import.ImportDroppedCommand.Execute(paths);
        }
    }
}