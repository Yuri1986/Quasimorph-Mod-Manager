using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.VisualTree;

using QMM.Tests.Common.Headless.Services;

namespace QMM.Tests.UI.Library.WhenRemovingFromTheList;

/// <summary>
/// The Delete key and the row's context menu item on the real view (spec "Remove").
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldRemoveTheSelectedMod(HeadlessSession session)
{
    [Test]
    public async Task WhenPressingDelete()
    {
        var removed = await session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var list = library.Find<ListBox>("Library.List");
            library.ViewModel.Library.SelectedMod = library.ViewModel.Library.Mods.Single(row => row.Folder == "ShowHunger");
            LibraryWindow.Settle(library.Window);
            list.ContainerFromItem(library.ViewModel.Library.SelectedMod)!.Focus();
            library.Window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
            library.Window.KeyRelease(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
            LibraryWindow.Settle(library.Window);
            var result = string.Join(",", library.Builder.Removal.Requests.Select(mod => mod.Folder));
            library.Window.Close();
            return result;
        });

        await Assert.That(removed).IsEqualTo("ShowHunger");
    }

    [Test]
    public async Task FromTheRowsContextMenu()
    {
        var (header, removed) = await session.Dispatch(async () =>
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