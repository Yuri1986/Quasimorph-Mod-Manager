using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;

using QMM.Core.Library.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Library.WhenSortingInactiveList;

/// <summary>
/// Issue #177 on the real view: the sort button above the Inactive list names the order, and its menu's entries sort
/// the list.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldSortFromTheMenu
{
    private readonly HeadlessSession _session;

    public ShouldSortFromTheMenu(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task TheButton_NamesTheOrder_AndAMenuEntrySortsTheList()
    {
        var (label, entries, checkedEntry, before, after, newLabel) = await _session.Dispatch(async () =>
        {
            // Every mod inactive, so the list has rows to sort.
            var builder = new MainWindowViewModelBuilder();
            var install = new LibraryFixture().ExistingInstall();
            builder.UseLibrary(install with { LoadOrder = new ModLoadOrder([], [.. install.Mods.Select(mod => mod.UniqueModName).OfType<string>()]) });
            var library = await LibraryWindow.ShowAsync(builder);
            var text = library.Find<TextBlock>("Library.Inactive.Sort.Text").Text;
            var button = library.Find<Button>("Library.Inactive.Sort");
            var centre = library.CentreOf(button);
            library.Window.MouseDown(centre, MouseButton.Left);
            library.Window.MouseUp(centre, MouseButton.Left);
            LibraryWindow.Settle(library.Window);
            var menu = (button.Flyout as MenuFlyout)!;
            var shownItems = menu.Items.Count;
            var isChecked = library.ViewModel.Library.Inactive.Sort!.Options.Single(option => option.IsChecked).Label;
            var shownBefore = library.ShownFolders("Library.Inactive.List");
            await library.ViewModel.Library.Inactive.Sort.ChooseAsync(new ModSortOrder(ModSortKey.Name, SortDirection.Descending));
            menu.Hide();
            LibraryWindow.Settle(library.Window);
            var result = (text, shownItems, isChecked, shownBefore, library.ShownFolders("Library.Inactive.List"),
                library.Find<TextBlock>("Library.Inactive.Sort.Text").Text);
            library.Window.Close();
            return result;
        });

        await Assert.That(label).IsEqualTo("Name, A to Z");
        await Assert.That(entries).IsEqualTo(8);
        await Assert.That(checkedEntry).IsEqualTo("Name, A to Z");
        await Assert.That(after).IsNotEqualTo(before);
        await Assert.That(after.Split(',')).IsEquivalentTo(before.Split(','));
        await Assert.That(newLabel).IsEqualTo("Name, Z to A");
    }
}