using Avalonia.Automation;
using Avalonia.Controls;

using QMM.Tests.Common.Headless.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenOpeningARowsMenuWithSeveralSelected;

/// <summary>
/// With several rows selected, a row's context menu starts with the selection bar's actions (issue #156): Activate or
/// Deactivate selected, Sync selected and Remove selected. With one row selected they are hidden and disabled.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldOfferTheSelectionActions
{
    private const string Backpack = "3348894966 Double Backpack Size";
    private const string IngameMenu = "blvcknwh1te_QM_MCM_IngameMenu";
    private const string Selection = "Library.Mod.Selection.Primary,Library.Mod.Selection.Sync,Library.Mod.Selection.Remove";

    private readonly HeadlessSession _session;

    public ShouldOfferTheSelectionActions(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task DeactivateSelected_MovesEverySelectedRow()
    {
        var (shown, header, removeHeader, inactive) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            library.Find<ListBoxItem>($"Library.Mod.{Backpack}").IsSelected = true;
            library.Find<ListBoxItem>($"Library.Mod.{IngameMenu}").IsSelected = true;
            LibraryWindow.Settle(library.Window);
            var menu = RowMenu.Open(library, Backpack);
            var visible = menu.Items(item => item.IsVisible && item.IsEffectivelyEnabled);
            var primary = menu.Item("Library.Mod.Selection.Primary");
            var result = (visible, primary.Header as string, menu.Item("Library.Mod.Selection.Remove").Header as string);
            primary.Command!.Execute(primary.CommandParameter);
            menu.Menu.Close();
            LibraryWindow.Settle(library.Window);
            var shownInactive = library.ShownFolders("Library.Inactive.List");
            library.Window.Close();
            return (result.visible, result.Item2, result.Item3, shownInactive);
        });

        await Assert.That(shown).StartsWith(Selection);
        await Assert.That(header).IsEqualTo("Deactivate selected");
        await Assert.That(removeHeader).IsEqualTo("Remove selected (2)...");
        await Assert.That(inactive).Contains(Backpack);
        await Assert.That(inactive).Contains(IngameMenu);
    }

    [Test]
    public async Task WithOneRowSelected_TheSelectionActionsAreHiddenAndDisabled()
    {
        var (visibleOrEnabled, rowItems) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            library.Find<ListBoxItem>($"Library.Mod.{Backpack}").IsSelected = true;
            LibraryWindow.Settle(library.Window);
            var menu = RowMenu.Open(library, Backpack);
            var result = (
                menu.Items(item => AutomationId(item).StartsWith("Library.Mod.Selection.", StringComparison.Ordinal)
                    && (item.IsVisible || item.IsEffectivelyEnabled)),
                menu.Items(item => item.IsVisible));
            menu.Menu.Close();
            library.Window.Close();
            return result;
        });

        await Assert.That(visibleOrEnabled).IsEmpty();
        await Assert.That(rowItems).Contains("Library.Mod.Deactivate");
    }

    private static string AutomationId(MenuItem item) => AutomationProperties.GetAutomationId(item) ?? string.Empty;
}