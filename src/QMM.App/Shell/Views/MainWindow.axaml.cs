using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;

using QMM.App.Shell.ViewModels;

namespace QMM.App.Shell.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);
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