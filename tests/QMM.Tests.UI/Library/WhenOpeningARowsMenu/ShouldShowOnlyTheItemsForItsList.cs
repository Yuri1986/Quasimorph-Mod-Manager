using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using QMM.Tests.Common.Headless.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenOpeningARowsMenu;

/// <summary>
/// An inactive row shows no load position, no drag grip and no Deactivate or Move items; an active row shows no
/// Activate item (spec "Library view").
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowOnlyTheItemsForItsList
{
    private readonly HeadlessSession _session;

    public ShouldShowOnlyTheItemsForItsList(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task ForAnInactiveRow()
    {
        var (shownItems, positionShown, gripShown) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var menu = RowMenu.Open(library, "ShowHunger");
            var result = (menu.Items(item => item.IsVisible), PositionShown(menu.Row), GripShown(menu.Row));
            menu.Menu.Close();
            library.Window.Close();
            return result;
        });

        await Assert.That(shownItems).IsEqualTo("Library.Mod.Activate,Library.Mod.BackUp,Library.Mod.Remove");
        await Assert.That(positionShown).IsFalse();
        await Assert.That(gripShown).IsFalse();
    }

    [Test]
    public async Task ForAnActiveRow()
    {
        var (shownItems, positionShown, gripShown) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var menu = RowMenu.Open(library, "MCM");
            var result = (menu.Items(item => item.IsVisible), PositionShown(menu.Row), GripShown(menu.Row));
            menu.Menu.Close();
            library.Window.Close();
            return result;
        });

        await Assert.That(shownItems)
            .IsEqualTo("Library.Mod.Deactivate,Library.Mod.MoveUp,Library.Mod.MoveDown,Library.Mod.BackUp,Library.Mod.Remove");
        await Assert.That(positionShown).IsTrue();
        await Assert.That(gripShown).IsTrue();
    }

    private static bool PositionShown(ListBoxItem row) => row.GetVisualDescendants().OfType<TextBlock>()
        .Single(text => AutomationProperties.GetAutomationId(text) == "Library.Mod.Position").IsEffectivelyVisible;

    // The grip is the row's first column.
    private static bool GripShown(ListBoxItem row) => row.GetVisualDescendants().OfType<Grid>()
        .First(grid => grid.ContextMenu is not null).Children.First(child => Grid.GetColumn(child) == 0).IsEffectivelyVisible;
}