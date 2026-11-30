using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;

using QMM.App.Library.Views;
using QMM.App.Operations.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Library.WhenEditingLoadOrder;

/// <summary>
/// The enabled checkbox, drag and drop, and Alt+Up on the real view (spec "Enable, disable and load order").
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldWriteFromTheList(HeadlessSession session)
{
    private const string Backpack = "3348894966 Double Backpack Size";

    [Test]
    public async Task ClickingTheCheckbox_DisablesTheMod()
    {
        var (disabled, isChecked) = await session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var checkBox = library.Find<CheckBox>($"Library.Mod.Enabled.{Backpack}");
            var centre = library.CentreOf(checkBox);
            library.Window.MouseDown(centre, MouseButton.Left);
            library.Window.MouseUp(centre, MouseButton.Left);
            LibraryWindow.Settle(library.Window);
            var result = (string.Join(",", library.Builder.ModPrefs.Current!.Disabled), checkBox.IsChecked);
            library.Window.Close();
            return result;
        });

        await Assert.That(disabled).IsEqualTo("ShowHunger,DoubleBackpackSize");
        await Assert.That(isChecked).IsFalse();
    }

    [Test]
    public async Task ARefusedClick_LeavesTheCheckboxAsItWas()
    {
        var (writes, isChecked) = await session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder();
            var library = await LibraryWindow.ShowAsync(builder);
            builder.Guard.Decision = GuardDecision.Refused;
            var checkBox = library.Find<CheckBox>($"Library.Mod.Enabled.{Backpack}");
            var centre = library.CentreOf(checkBox);
            library.Window.MouseDown(centre, MouseButton.Left);
            library.Window.MouseUp(centre, MouseButton.Left);
            LibraryWindow.Settle(library.Window);
            var result = (builder.ModPrefs.WriteCount, checkBox.IsChecked);
            library.Window.Close();
            return result;
        });

        await Assert.That(writes).IsEqualTo(0);
        await Assert.That(isChecked).IsTrue();
    }

    [Test]
    public async Task DroppingARowOnAnother_MovesIt()
    {
        var (order, shown) = await session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var target = library.CentreOf(library.Find<ListBoxItem>($"Library.Mod.{Backpack}"));
            var data = new DataTransfer();
            data.Add(DataTransferItem.Create(LibraryView.ModFolderFormat, "ShowHunger"));
            library.Window.DragDrop(target, RawDragEventType.DragEnter, data, DragDropEffects.Move, RawInputModifiers.None);
            library.Window.DragDrop(target, RawDragEventType.DragOver, data, DragDropEffects.Move, RawInputModifiers.None);
            library.Window.DragDrop(target, RawDragEventType.Drop, data, DragDropEffects.Move, RawInputModifiers.None);
            LibraryWindow.Settle(library.Window);
            var result = (string.Join(",", library.Builder.ModPrefs.Current!.Order), library.ShownFolders());
            library.Window.Close();
            return result;
        });

        await Assert.That(order).IsEqualTo("ShowHunger,DoubleBackpackSize,Crynano_ModConfigMenu,blvcknwh1te_QM_MCM_IngameMenu");
        await Assert.That(shown).StartsWith($"ShowHunger,{Backpack},");
    }

    [Test]
    public async Task AltUp_MovesTheSelectedRow()
    {
        var order = await session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var list = library.Find<ListBox>("Library.List");
            library.ViewModel.Library.SelectedMod = library.ViewModel.Library.Mods.Single(row => row.Folder == "ShowHunger");
            LibraryWindow.Settle(library.Window);
            list.ContainerFromItem(library.ViewModel.Library.SelectedMod)!.Focus();
            library.Window.KeyPress(Key.Up, RawInputModifiers.Alt, PhysicalKey.ArrowUp, null);
            library.Window.KeyRelease(Key.Up, RawInputModifiers.Alt, PhysicalKey.ArrowUp, null);
            LibraryWindow.Settle(library.Window);
            var result = string.Join(",", library.Builder.ModPrefs.Current!.Order);
            library.Window.Close();
            return result;
        });

        await Assert.That(order).IsEqualTo("DoubleBackpackSize,Crynano_ModConfigMenu,ShowHunger,blvcknwh1te_QM_MCM_IngameMenu");
    }
}