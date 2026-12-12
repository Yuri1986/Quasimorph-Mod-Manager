using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;

using QMM.Tests.Common.Headless.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenRemovingFromTheList;

/// <summary>
/// The Delete key, the selection bar and the row's context menu item on the real view (spec "Remove", and "Library
/// view": selecting several mods).
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldRemoveTheSelectedMod
{
    private readonly HeadlessSession _session;

    public ShouldRemoveTheSelectedMod(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task WhenPressingDelete()
    {
        var removed = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var list = library.Find<ListBox>("Library.Inactive.List");
            var row = library.ViewModel.Library.Mods.Single(candidate => candidate.Folder == "ShowHunger");
            library.ViewModel.Library.Inactive.Select([row]);
            LibraryWindow.Settle(library.Window);
            list.ContainerFromItem(row)!.Focus();
            library.Window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
            library.Window.KeyRelease(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
            LibraryWindow.Settle(library.Window);
            var result = string.Join(",", library.Builder.Removal.BatchRequests.Single().Select(mod => mod.Folder));
            library.Window.Close();
            return result;
        });

        await Assert.That(removed).IsEqualTo("ShowHunger");
    }

    [Test]
    public async Task WhenCtrlClickingTwoRows_ThenClickingTheSelectionBarsRemove()
    {
        var (selected, text, removed) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            foreach (var (folder, modifiers) in new[] { ("blvcknwh1te_QM_MCM_IngameMenu", RawInputModifiers.None), ("MCM", RawInputModifiers.Control) })
            {
                var centre = library.CentreOf(library.Find<ListBoxItem>($"Library.Mod.{folder}"));
                library.Window.MouseDown(centre, MouseButton.Left, modifiers);
                library.Window.MouseUp(centre, MouseButton.Left, modifiers);
                LibraryWindow.Settle(library.Window);
            }

            var selectedFolders = string.Join(",", library.ViewModel.Library.Active.SelectedRows.Select(row => row.Folder));
            var selectionText = library.Find<TextBlock>("Library.Active.Selection.Text").Text;
            var button = library.Find<Button>("Library.Active.Selection.Remove");
            var centreOfButton = library.CentreOf(button);
            library.Window.MouseDown(centreOfButton, MouseButton.Left);
            library.Window.MouseUp(centreOfButton, MouseButton.Left);
            LibraryWindow.Settle(library.Window);
            var result = (selectedFolders, selectionText,
                string.Join(",", library.Builder.Removal.BatchRequests.Single().Select(mod => mod.Folder)));
            library.Window.Close();
            return result;
        });

        await Assert.That(selected).IsEqualTo("blvcknwh1te_QM_MCM_IngameMenu,MCM");
        await Assert.That(text).IsEqualTo("2 mods selected");
        // In list order.
        await Assert.That(removed).IsEqualTo("MCM,blvcknwh1te_QM_MCM_IngameMenu");
    }

    [Test]
    public async Task FromTheRowsContextMenu()
    {
        var (header, removed) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var row = library.Find<ListBoxItem>("Library.Mod.ShowHunger").GetVisualDescendants().OfType<Grid>().First(grid => grid.ContextMenu is not null);
            row.ContextMenu!.Open(row);
            LibraryWindow.Settle(library.Window);
            var menuItem = row.ContextMenu.Items.OfType<MenuItem>()
                .Single(candidate => AutomationProperties.GetAutomationId(candidate) == "Library.Mod.Remove");
            menuItem.Command!.Execute(menuItem.CommandParameter);
            LibraryWindow.Settle(library.Window);
            var result = (menuItem.Header, string.Join(",", library.Builder.Removal.Requests.Select(mod => mod.Folder)));
            row.ContextMenu.Close();
            library.Window.Close();
            return result;
        });

        await Assert.That(header).IsEqualTo("_Remove...");
        await Assert.That(removed).IsEqualTo("ShowHunger");
    }
}