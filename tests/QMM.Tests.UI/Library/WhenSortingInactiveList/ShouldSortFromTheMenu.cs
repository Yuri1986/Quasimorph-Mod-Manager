using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;

using CommunityToolkit.Mvvm.Input;

using QMM.Core.Library.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.UI.Support.Services;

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
        var (label, entries, checkedEntry, checkedAfter, before, after, newLabel) = await _session.Dispatch(async () =>
        {
            // Every mod inactive, so the list has rows to sort.
            var builder = new MainWindowViewModelBuilder();
            var install = new LibraryFixture().ExistingInstall();
            builder.UseLibrary(install with { LoadOrder = new ModLoadOrder([], [.. install.Mods.Select(mod => mod.UniqueModName).OfType<string>()]) });
            var library = await LibraryWindow.ShowAsync(builder);
            var text = library.Find<TextBlock>("Library.Inactive.Sort.Text").Text;
            var button = library.Find<Button>("Library.Inactive.Sort");
            var centre = library.CentreOf(button);
            // The menu's entries live in the flyout's popup, outside the window's tree: collect them as they load.
            var shownEntries = new List<MenuItem>();
            using var collect = Control.LoadedEvent.AddClassHandler(typeof(MenuItem), (sender, _) => shownEntries.Add((MenuItem)sender!));
            library.Window.MouseDown(centre, MouseButton.Left);
            library.Window.MouseUp(centre, MouseButton.Left);
            LibraryWindow.Settle(library.Window);
            var menu = (button.Flyout as MenuFlyout)!;
            var isChecked = shownEntries.Single(entry => entry.IsChecked).Header as string;
            var shownBefore = library.ShownFolders("Library.Inactive.List");
            // The entry's own bindings (Command, CommandParameter) run the sort, as a click on it does.
            var descending = shownEntries.Single(entry => AutomationProperties.GetAutomationId(entry) == "Library.Inactive.Sort.Name.Descending");
            await ((IAsyncRelayCommand)descending.Command!).ExecuteAsync(descending.CommandParameter);
            LibraryWindow.Settle(library.Window);
            var checkedAfter = string.Join(";", shownEntries.Where(entry => entry.IsChecked).Select(entry => entry.Header));
            menu.Hide();
            LibraryWindow.Settle(library.Window);
            var result = (text, shownEntries.Count, isChecked, checkedAfter, shownBefore, library.ShownFolders("Library.Inactive.List"),
                library.Find<TextBlock>("Library.Inactive.Sort.Text").Text);
            library.Window.Close();
            return result;
        });

        await Assert.That(label).IsEqualTo("Name, A to Z");
        await Assert.That(entries).IsEqualTo(8);
        await Assert.That(checkedEntry).IsEqualTo("Name, A to Z");
        await Assert.That(checkedAfter).IsEqualTo("Name, Z to A");
        await Assert.That(after).IsNotEqualTo(before);
        await Assert.That(after.Split(',')).IsEquivalentTo(before.Split(','));
        await Assert.That(newLabel).IsEqualTo("Name, Z to A");
    }
}