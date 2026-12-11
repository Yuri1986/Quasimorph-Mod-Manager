using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Views;

/// <summary>
/// The Inactive and Active lists (each a <see cref="ModListView" />). Code-behind only wires input the bindings can't
/// express: pressing an active row (its grip or anywhere else on it) and dragging it moves it in the load order
/// (issue #176). The drag follows the pointer inside the list, with the pointer captured, rather than the system's drag
/// and drop. While it runs, the row it would land on shows a line where it goes, and the list scrolls near its edges.
/// The main window sizes the two list columns (<see cref="InactiveColumn" />, <see cref="ActiveColumn" />) from the
/// saved pane sizes.
/// </summary>
public partial class LibraryView : UserControl
{
    /// <summary>
    /// The class of the row the dragged row lands before (dragging up).
    /// </summary>
    public const string DropBeforeClass = "dropBefore";

    /// <summary>
    /// The class of the row the dragged row lands after (dragging down).
    /// </summary>
    public const string DropAfterClass = "dropAfter";

    private const double DragThreshold = 4;

    // How close to the list's top or bottom edge the pointer scrolls it while dragging, and by how much per move.
    private const double ScrollMargin = 24;
    private const double ScrollStep = 10;

    private ModRowViewModel? _pressedRow;
    private Point _pressedAt;
    private ModRowViewModel? _dragged;
    private ListBoxItem? _dropItem;

    public LibraryView()
    {
        InitializeComponent();
        var rows = ActiveList.Rows;
        rows.AddHandler(PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        rows.AddHandler(PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
        rows.AddHandler(PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        rows.AddHandler(PointerCaptureLostEvent, OnPointerCaptureLost, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>
    /// The Inactive list's column; the splitter between the lists changes its width.
    /// </summary>
    public ColumnDefinition InactiveColumn => ListsGrid.ColumnDefinitions[0];

    /// <summary>
    /// The Active list's column; the splitter between the lists changes its width.
    /// </summary>
    public ColumnDefinition ActiveColumn => ListsGrid.ColumnDefinitions[2];

    private static ListBoxItem? ItemAt(object? source) =>
        (source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true);

    private bool CanDrag => DataContext is LibraryViewModel { Active.IsFiltered: false };

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var point = e.GetCurrentPoint(ActiveList.Rows);
        _pressedRow = point.Properties.IsLeftButtonPressed && CanDrag && ItemAt(e.Source)?.DataContext is ModRowViewModel { IsActive: true } row
            ? row
            : null;
        _pressedAt = point.Position;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        var rows = ActiveList.Rows;
        var position = e.GetPosition(rows);
        if (_dragged is null)
        {
            if (_pressedRow is null || !e.GetCurrentPoint(rows).Properties.IsLeftButtonPressed)
            {
                return;
            }

            var delta = position - _pressedAt;
            if (Math.Abs(delta.X) < DragThreshold && Math.Abs(delta.Y) < DragThreshold)
            {
                return;
            }

            _dragged = _pressedRow;
            _pressedRow = null;
            e.Pointer.Capture(rows);
        }

        e.Handled = true;
        ScrollNearEdges(rows, position);
        ShowDropTarget(TargetAt(rows, position));
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _pressedRow = null;
        if (_dragged is not { } dragged)
        {
            return;
        }

        e.Handled = true;
        var target = TargetAt(ActiveList.Rows, e.GetPosition(ActiveList.Rows));
        EndDrag();
        e.Pointer.Capture(null);
        if (target?.DataContext is ModRowViewModel targetRow
            && !ReferenceEquals(targetRow, dragged)
            && CanDrag
            && DataContext is LibraryViewModel library)
        {
            library.Move(dragged, targetRow);
        }
    }

    private void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => EndDrag();

    private void EndDrag()
    {
        _dragged = null;
        ShowDropTarget(null);
    }

    // The active row under the pointer, if any; a row of the same list only, and never while the list is filtered.
    private static ListBoxItem? TargetAt(ListBox rows, Point position) =>
        ItemAt(rows.InputHitTest(position)) is { DataContext: ModRowViewModel { IsActive: true } } item ? item : null;

    private void ShowDropTarget(ListBoxItem? item)
    {
        if (_dropItem is not null && !ReferenceEquals(_dropItem, item))
        {
            _dropItem.Classes.Remove(DropBeforeClass);
            _dropItem.Classes.Remove(DropAfterClass);
        }

        _dropItem = item;
        if (item?.DataContext is not ModRowViewModel target || _dragged is not { } dragged || ReferenceEquals(target, dragged))
        {
            item?.Classes.Remove(DropBeforeClass);
            item?.Classes.Remove(DropAfterClass);
            return;
        }

        // The load order moves a row after its target when dragged down and before it when dragged up.
        var down = (dragged.LoadPosition ?? 0) < (target.LoadPosition ?? 0);
        item.Classes.Set(DropAfterClass, down);
        item.Classes.Set(DropBeforeClass, !down);
    }

    private static void ScrollNearEdges(ListBox rows, Point position)
    {
        if (rows.Scroll is not ScrollViewer viewer)
        {
            return;
        }

        var offset = viewer.Offset;
        if (position.Y < ScrollMargin)
        {
            viewer.Offset = offset.WithY(Math.Max(0, offset.Y - ScrollStep));
        }
        else if (position.Y > rows.Bounds.Height - ScrollMargin)
        {
            viewer.Offset = offset.WithY(offset.Y + ScrollStep);
        }
    }
}