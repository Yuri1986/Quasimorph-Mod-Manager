using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace QMM.Tests.UI.Support.Services;

/// <summary>
/// A row of the library lists with its context menu open. Create and close it inside one headless dispatch.
/// </summary>
public sealed class RowMenu
{
    private RowMenu(ListBoxItem row, ContextMenu menu)
    {
        Row = row;
        Menu = menu;
    }

    public ListBoxItem Row { get; }

    public ContextMenu Menu { get; }

    /// <summary>
    /// Opens the context menu of the row of <paramref name="folder" />.
    /// </summary>
    public static RowMenu Open(LibraryWindow library, string folder)
    {
        ArgumentNullException.ThrowIfNull(library);
        var row = library.Find<ListBoxItem>($"Library.Mod.{folder}");
        var owner = row.GetVisualDescendants().OfType<Grid>().First(grid => grid.ContextMenu is not null);
        owner.ContextMenu!.Open(owner);
        LibraryWindow.Settle(library.Window);
        return new RowMenu(row, owner.ContextMenu);
    }

    /// <summary>
    /// The menu item with <paramref name="automationId" />.
    /// </summary>
    public MenuItem Item(string automationId) =>
        Menu.Items.OfType<MenuItem>().Single(item => AutomationProperties.GetAutomationId(item) == automationId);

    /// <summary>
    /// The AutomationIds of the menu items for which <paramref name="predicate" /> holds, in menu order.
    /// </summary>
    public string Items(Func<MenuItem, bool> predicate) => string.Join(
        ",",
        Menu.Items.OfType<MenuItem>().Where(predicate).Select(item => AutomationProperties.GetAutomationId(item)));
}