using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;

using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenShowingLibrary;

/// <summary>
/// Spec acceptance test 1 (listing): every folder is listed, in the Inactive list or in the Active list in load order,
/// and the details panel shows the selected mod.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldListEveryMod
{
    private const string Backpack = "3348894966 Double Backpack Size";
    private static readonly string[] DetailFields = ["Title", "UniqueModName", "Source", "State", "Version", "Folder", "Needs"];

    private readonly HeadlessSession _session;

    public ShouldListEveryMod(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task InTheInactiveAndActiveLists()
    {
        var (inactive, active, summary) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var result = (
                library.ShownFolders("Library.Inactive.List"),
                library.ShownFolders("Library.Active.List"),
                library.Find<TextBlock>("Library.Active.Summary").Text);
            library.Window.Close();
            return result;
        });

        await Assert.That(inactive).IsEqualTo("ShowHunger");
        await Assert.That(active).IsEqualTo($"{Backpack},3469678797 Mod Configuration Menu,MCM,blvcknwh1te_QM_MCM_IngameMenu");
        await Assert.That(summary).IsEqualTo("4 loaded, in load order");
    }

    [Test]
    public async Task WithTheSelectedModInTheDetailsPanel()
    {
        var details = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var centre = library.CentreOf(library.Find<ListBoxItem>($"Library.Mod.{Backpack}"));
            library.Window.MouseDown(centre, MouseButton.Left);
            library.Window.MouseUp(centre, MouseButton.Left);
            LibraryWindow.Settle(library.Window);
            var result = DetailFields.Select(id => library.Find<TextBlock>($"Details.{id}").Text ?? string.Empty)
                .ToList();
            library.Window.Close();
            return result;
        });

        await Assert.That(details).IsEquivalentTo(
            ["Double Backpack Size", "DoubleBackpackSize", "Workshop 3348894966", "Active, position 1", "Unknown baseline", Backpack, "Nothing"],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task OrSayThatThereAreNone()
    {
        var (inactiveEmpty, activeEmpty, noDetails) = await _session.Dispatch(() =>
        {
            var window = new MainWindow { DataContext = new MainWindowViewModelBuilder().Build() };
            window.Show();
            var texts = window.GetVisualDescendants().OfType<TextBlock>().ToList();
            bool IsShown(string id) => texts.Single(text => AutomationProperties.GetAutomationId(text) == id).IsVisible;
            var result = (IsShown("Library.Inactive.Empty"), IsShown("Library.Active.Empty"), IsShown("Details.None"));
            window.Close();
            return result;
        });

        await Assert.That(inactiveEmpty).IsTrue();
        await Assert.That(activeEmpty).IsTrue();
        await Assert.That(noDetails).IsTrue();
    }
}