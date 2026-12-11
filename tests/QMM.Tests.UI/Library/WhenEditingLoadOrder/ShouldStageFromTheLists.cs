using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;

using QMM.App.Library.ViewModels;
using QMM.App.Library.Views;
using QMM.Tests.Common.Headless.Services;

namespace QMM.Tests.UI.Library.WhenEditingLoadOrder;

/// <summary>
/// Double-click, Enter, the » column button, drag and drop, Alt+Up and Save on the real view (spec "Enable, disable
/// and load order"): every edit is staged until Save.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldStageFromTheLists
{
    private const string Backpack = "3348894966 Double Backpack Size";
    private const string IngameMenu = "blvcknwh1te_QM_MCM_IngameMenu";

    private readonly HeadlessSession _session;

    public ShouldStageFromTheLists(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task DoubleClickingAnActiveRow_DeactivatesIt_UntilSave()
    {
        var (inactive, writes, saveText, disabled) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var row = library.Find<ListBoxItem>($"Library.Mod.{Backpack}");

            // Selected before the clicks: the first selection renders the details panel, which on a busy machine
            // took longer than the double-click time (the headless clicks carry real timestamps).
            row.IsSelected = true;
            LibraryWindow.Settle(library.Window);
            var centre = library.CentreOf(row);
            library.Window.MouseDown(centre, MouseButton.Left);
            library.Window.MouseUp(centre, MouseButton.Left);
            library.Window.MouseDown(centre, MouseButton.Left, RawInputModifiers.None);
            library.Window.MouseUp(centre, MouseButton.Left, RawInputModifiers.None);
            LibraryWindow.Settle(library.Window);
            var shownInactive = library.ShownFolders("Library.Inactive.List");
            var writesBefore = library.Builder.ModPrefs.WriteCount;
            var text = library.Find<TextBlock>("StatusBar.Save.Text").Text;
            Click(library, library.Find<Button>("StatusBar.Save"));
            var result = (shownInactive, writesBefore, text, string.Join(",", library.Builder.ModPrefs.Current!.Disabled));
            library.Window.Close();
            return result;
        });

        await Assert.That(inactive).IsEqualTo($"{Backpack},ShowHunger");
        await Assert.That(writes).IsEqualTo(0);
        await Assert.That(saveText).IsEqualTo("Apply to game (1)");
        await Assert.That(disabled).IsEqualTo("ShowHunger,DoubleBackpackSize");
    }

    [Test]
    public async Task TheColumnButton_ActivatesTheSelectedInactiveMod()
    {
        var active = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var centre = library.CentreOf(library.Find<ListBoxItem>("Library.Mod.ShowHunger"));
            library.Window.MouseDown(centre, MouseButton.Left);
            library.Window.MouseUp(centre, MouseButton.Left);
            LibraryWindow.Settle(library.Window);
            Click(library, library.Find<Button>("Library.Activate"));
            var result = library.ShownFolders("Library.Active.List");
            library.Window.Close();
            return result;
        });

        await Assert.That(active).EndsWith(",ShowHunger");
    }

    [Test]
    public async Task Enter_ActivatesTheSelectedInactiveMod_AndDeactivatesTheSelectedActiveOne()
    {
        var (afterActivate, afterDeactivate) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var showHunger = library.ViewModel.Library.Mods.Single(candidate => candidate.Folder == "ShowHunger");
            PressEnterOn(library, "Library.Inactive.List", showHunger, library.ViewModel.Library.Inactive);
            var activated = library.ShownFolders("Library.Active.List");
            var backpack = library.ViewModel.Library.Mods.Single(candidate => candidate.Folder == Backpack);
            PressEnterOn(library, "Library.Active.List", backpack, library.ViewModel.Library.Active);
            var deactivated = library.ShownFolders("Library.Inactive.List");
            library.Window.Close();
            return (activated, deactivated);
        });

        await Assert.That(afterActivate).EndsWith(",ShowHunger");
        await Assert.That(afterDeactivate).Contains(Backpack);
    }

    [Test]
    public async Task DroppingARowOnAnother_MovesIt()
    {
        var shown = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var target = library.CentreOf(library.Find<ListBoxItem>($"Library.Mod.{Backpack}"));
            var data = new DataTransfer();
            data.Add(DataTransferItem.Create(LibraryView.ModFolderFormat, IngameMenu));
            library.Window.DragDrop(target, RawDragEventType.DragEnter, data, DragDropEffects.Move, RawInputModifiers.None);
            library.Window.DragDrop(target, RawDragEventType.DragOver, data, DragDropEffects.Move, RawInputModifiers.None);
            library.Window.DragDrop(target, RawDragEventType.Drop, data, DragDropEffects.Move, RawInputModifiers.None);
            LibraryWindow.Settle(library.Window);
            var result = library.ShownFolders("Library.Active.List");
            library.Window.Close();
            return result;
        });

        await Assert.That(shown).StartsWith($"{IngameMenu},{Backpack},");
    }

    [Test]
    public async Task AltUp_MovesTheSelectedRow()
    {
        var shown = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var list = library.Find<ListBox>("Library.Active.List");
            var row = library.ViewModel.Library.Mods.Single(candidate => candidate.Folder == IngameMenu);
            library.ViewModel.Library.Active.Select([row]);
            LibraryWindow.Settle(library.Window);
            list.ContainerFromItem(row)!.Focus();
            library.Window.KeyPress(Key.Up, RawInputModifiers.Alt, PhysicalKey.ArrowUp, null);
            library.Window.KeyRelease(Key.Up, RawInputModifiers.Alt, PhysicalKey.ArrowUp, null);
            LibraryWindow.Settle(library.Window);
            var result = library.ShownFolders("Library.Active.List");
            library.Window.Close();
            return result;
        });

        await Assert.That(shown).IsEqualTo($"{Backpack},{IngameMenu},3469678797 Mod Configuration Menu,MCM");
    }

    private static void PressEnterOn(LibraryWindow library, string listAutomationId, ModRowViewModel row, ModListViewModel list)
    {
        list.Select([row]);
        LibraryWindow.Settle(library.Window);
        library.Find<ListBox>(listAutomationId).ContainerFromItem(row)!.Focus();
        library.Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        library.Window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        LibraryWindow.Settle(library.Window);
    }

    private static void Click(LibraryWindow library, Control control)
    {
        var centre = library.CentreOf(control);
        library.Window.MouseDown(centre, MouseButton.Left);
        library.Window.MouseUp(centre, MouseButton.Left);
        LibraryWindow.Settle(library.Window);
    }
}