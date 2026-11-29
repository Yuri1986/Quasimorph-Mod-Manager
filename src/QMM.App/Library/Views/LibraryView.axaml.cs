using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Views;

/// <summary>
/// The library list. The code-behind only wires drag and drop to <see cref="LibraryViewModel.MoveAsync(ModRowViewModel, ModRowViewModel)" />:
/// a drag starts when the pointer moves a few pixels with the left button down on a row, and a drop on another row
/// moves the dragged mod there.
/// </summary>
public partial class LibraryView : UserControl
{
    /// <summary>
    /// The drag data: the dragged row's folder. It never leaves QMM.
    /// </summary>
    public static readonly DataFormat<string> ModFolderFormat = DataFormat.CreateInProcessFormat<string>("qmm-mod-folder");

    private const double DragThreshold = 4;

    private PointerPressedEventArgs? _pressed;
    private Point _pressedAt;

    public LibraryView()
    {
        InitializeComponent();
        ModList.AddHandler(PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        ModList.AddHandler(PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
        ModList.AddHandler(PointerReleasedEvent, (_, _) => _pressed = null, RoutingStrategies.Tunnel, handledEventsToo: true);
        ModList.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        ModList.AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private static ModRowViewModel? RowAt(object? source) =>
        (source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext as ModRowViewModel;

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var point = e.GetCurrentPoint(ModList);
        var onCheckBox = (e.Source as Visual)?.FindAncestorOfType<CheckBox>(includeSelf: true) is not null;
        _pressed = point.Properties.IsLeftButtonPressed && !onCheckBox && RowAt(e.Source) is not null ? e : null;
        _pressedAt = point.Position;
    }

    private async void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_pressed is not { } pressed || RowAt(pressed.Source) is not { } row)
        {
            return;
        }

        var delta = e.GetPosition(ModList) - _pressedAt;
        if (Math.Abs(delta.X) < DragThreshold && Math.Abs(delta.Y) < DragThreshold)
        {
            return;
        }

        _pressed = null;
        var data = new DataTransfer();
        data.Add(DataTransferItem.Create(ModFolderFormat, row.Folder));
        await DragDrop.DoDragDropAsync(pressed, data, DragDropEffects.Move);
    }

    private void OnDragOver(object? sender, DragEventArgs e) =>
        e.DragEffects = e.DataTransfer.Contains(ModFolderFormat) && RowAt(e.Source) is not null
            ? DragDropEffects.Move
            : DragDropEffects.None;

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (DataContext is not LibraryViewModel library
            || e.DataTransfer.TryGetValue(ModFolderFormat) is not { } folder
            || RowAt(e.Source) is not { } target
            || library.Mods.FirstOrDefault(row => row.Folder == folder) is not { } dragged)
        {
            return;
        }

        e.Handled = true;
        await library.MoveAsync(dragged, target);
    }
}