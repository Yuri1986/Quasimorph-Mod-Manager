using System.Windows.Input;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Views;

/// <summary>
/// The Inactive or the Active list of the library view (<see cref="ModListViewModel" />). The library view sets which
/// list it shows, the name its AutomationIds use and what Enter, Delete and the selection bar's buttons do. Code-behind
/// only declares those properties and wires a double-click on a row to the row's
/// <see cref="ModRowViewModel.ToggleActiveCommand" />, which moves it to the other list.
/// </summary>
public partial class ModListView : UserControl
{
    /// <summary>
    /// Defines <see cref="List" />.
    /// </summary>
    public static readonly StyledProperty<ModListViewModel?> ListProperty =
        AvaloniaProperty.Register<ModListView, ModListViewModel?>(nameof(List));

    /// <summary>
    /// Defines <see cref="ListName" />.
    /// </summary>
    public static readonly StyledProperty<string> ListNameProperty =
        AvaloniaProperty.Register<ModListView, string>(nameof(ListName), string.Empty);

    /// <summary>
    /// Defines <see cref="SearchName" />.
    /// </summary>
    public static readonly StyledProperty<string> SearchNameProperty =
        AvaloniaProperty.Register<ModListView, string>(nameof(SearchName), string.Empty);

    /// <summary>
    /// Defines <see cref="PrimaryText" />.
    /// </summary>
    public static readonly StyledProperty<string> PrimaryTextProperty =
        AvaloniaProperty.Register<ModListView, string>(nameof(PrimaryText), string.Empty);

    /// <summary>
    /// Defines <see cref="PrimaryCommand" />.
    /// </summary>
    public static readonly StyledProperty<ICommand?> PrimaryCommandProperty =
        AvaloniaProperty.Register<ModListView, ICommand?>(nameof(PrimaryCommand));

    /// <summary>
    /// Defines <see cref="SyncCommand" />.
    /// </summary>
    public static readonly StyledProperty<ICommand?> SyncCommandProperty =
        AvaloniaProperty.Register<ModListView, ICommand?>(nameof(SyncCommand));

    /// <summary>
    /// Defines <see cref="RemoveCommand" />.
    /// </summary>
    public static readonly StyledProperty<ICommand?> RemoveCommandProperty =
        AvaloniaProperty.Register<ModListView, ICommand?>(nameof(RemoveCommand));

    /// <summary>
    /// Defines <see cref="RemoveSelectedCommand" />.
    /// </summary>
    public static readonly StyledProperty<ICommand?> RemoveSelectedCommandProperty =
        AvaloniaProperty.Register<ModListView, ICommand?>(nameof(RemoveSelectedCommand));

    /// <summary>
    /// Defines <see cref="AllowsReorder" />.
    /// </summary>
    public static readonly StyledProperty<bool> AllowsReorderProperty =
        AvaloniaProperty.Register<ModListView, bool>(nameof(AllowsReorder));

    public ModListView()
    {
        InitializeComponent();
        ModRows.AddHandler(DoubleTappedEvent, OnDoubleTapped);
    }

    /// <summary>
    /// The list shown.
    /// </summary>
    public ModListViewModel? List
    {
        get => GetValue(ListProperty);
        set => SetValue(ListProperty, value);
    }

    /// <summary>
    /// The list's name in its AutomationIds: <c>Library.&lt;ListName&gt;.Search</c>, <c>Library.&lt;ListName&gt;.List</c>, ...
    /// </summary>
    public string ListName
    {
        get => GetValue(ListNameProperty);
        set => SetValue(ListNameProperty, value);
    }

    /// <summary>
    /// The search box's accessible name, which also starts its placeholder: "Search inactive mods".
    /// </summary>
    public string SearchName
    {
        get => GetValue(SearchNameProperty);
        set => SetValue(SearchNameProperty, value);
    }

    /// <summary>
    /// The selection bar's first button, which also ends its AutomationId: "Activate" or "Deactivate".
    /// </summary>
    public string PrimaryText
    {
        get => GetValue(PrimaryTextProperty);
        set => SetValue(PrimaryTextProperty, value);
    }

    /// <summary>
    /// What Enter in the list and the selection bar's <see cref="PrimaryText" /> button do.
    /// </summary>
    public ICommand? PrimaryCommand
    {
        get => GetValue(PrimaryCommandProperty);
        set => SetValue(PrimaryCommandProperty, value);
    }

    /// <summary>
    /// The selection bar's Sync button.
    /// </summary>
    public ICommand? SyncCommand
    {
        get => GetValue(SyncCommandProperty);
        set => SetValue(SyncCommandProperty, value);
    }

    /// <summary>
    /// The selection bar's Remove button.
    /// </summary>
    public ICommand? RemoveCommand
    {
        get => GetValue(RemoveCommandProperty);
        set => SetValue(RemoveCommandProperty, value);
    }

    /// <summary>
    /// What Delete in the list does.
    /// </summary>
    public ICommand? RemoveSelectedCommand
    {
        get => GetValue(RemoveSelectedCommandProperty);
        set => SetValue(RemoveSelectedCommandProperty, value);
    }

    /// <summary>
    /// Whether rows can be dragged to a new place (the Active list's load order); dropping is off while a search
    /// filters the list, and a hint says so.
    /// </summary>
    public bool AllowsReorder
    {
        get => GetValue(AllowsReorderProperty);
        set => SetValue(AllowsReorderProperty, value);
    }

    /// <summary>
    /// The list box of rows, for the library view's drag-and-drop wiring.
    /// </summary>
    public ListBox Rows => ModRows;

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext is ModRowViewModel row)
        {
            e.Handled = true;
            row.ToggleActiveCommand.Execute(null);
        }
    }
}