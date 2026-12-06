using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Views;

/// <summary>
/// The Inactive and Active lists. Code-behind only wires input the bindings can't express: a double-click moves a row
/// to the other list, and dragging a row in the Active list moves it in the load order. The main window sizes the two
/// list columns (<see cref="InactiveColumn" />, <see cref="ActiveColumn" />) from the saved pane sizes.
/// </summary>
public partial class LibraryView : UserControl
{
    /// <summary>
    /// The drag data format: the dragged row's folder name.
    /// </summary>
    public static readonly DataFormat<string> ModFolderFormat = DataFormat.CreateInProcessFormat<string>("qmm-mod-folder");

    private const double DragThreshold = 4;

    private PointerPressedEventArgs? _pressed;
    private Point _pressedAt;

    public LibraryView()
    {
        InitializeComponent();
        InactiveList.AddHandler(DoubleTappedEvent, OnDoubleTapped);
        ActiveList.AddHandler(DoubleTappedEvent, OnDoubleTapped);
        ActiveList.AddHandler(PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        ActiveList.AddHandler(PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
        ActiveList.AddHandler(PointerReleasedEvent, (_, _) => _pressed = null, RoutingStrategies.Tunnel, handledEventsToo: true);
        ActiveList.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        ActiveList.AddHandler(DragDrop.DropEvent, OnDrop);
    }

    /// <summary>
    /// The Inactive list's column; the splitter between the lists changes its width.
    /// </summary>
    public ColumnDefinition InactiveColumn => ListsGrid.ColumnDefinitions[0];

    /// <summary>
    /// The Active list's column; the splitter between the lists changes its width.
    /// </summary>
    public ColumnDefinition ActiveColumn => ListsGrid.ColumnDefinitions[2];

    private static ModRowViewModel? RowAt(object? source) =>
        (source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext as ModRowViewModel;

    private bool CanDrag => DataContext is LibraryViewModel { Active.IsFiltered: false };

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (RowAt(e.Source) is { } row)
        {
            e.Handled = true;
            row.ToggleActiveCommand.Execute(null);
        }
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var point = e.GetCurrentPoint(ActiveList);
        _pressed = point.Properties.IsLeftButtonPressed && CanDrag && RowAt(e.Source) is not null ? e : null;
        _pressedAt = point.Position;
    }

    private async void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_pressed is not { } pressed || RowAt(pressed.Source) is not { } row)
        {
            return;
        }

        var delta = e.GetPosition(ActiveList) - _pressedAt;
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
        e.DragEffects = CanDrag && e.DataTransfer.Contains(ModFolderFormat) && RowAt(e.Source) is not null
            ? DragDropEffects.Move
            : DragDropEffects.None;

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (DataContext is not LibraryViewModel library
            || !CanDrag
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