using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.ModLists.Models;
using QMM.Core.ModLists.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.ModLists.WhenOpeningModListMenu;

/// <summary>
/// Spec "Mod lists": the top bar's Mod list ▾ shows the current list's name and opens the saved lists; clicking one
/// loads it and closes the menu. While "Default" is current, Rename and Delete are disabled.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldListTheSavedLists
{
    private readonly HeadlessSession _session;

    public ShouldListTheSavedLists(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task AndLoadTheClickedOne()
    {
        var (name, items, disabled, menuOpenAfter, current) = await _session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder();
            builder.ModLists.Document = new ModListsDocument(
                "Default",
                [new ModList("Default", [new("DoubleBackpackSize")]), new ModList("Hunger", [new("ShowHunger")])]);
            // "Default" doesn't hold every mod active in the game, so loading another list asks first.
            builder.Dialogs.Answer(OutOfStepListChoice.LoadWithoutSaving);
            var library = await LibraryWindow.ShowAsync(builder);
            await library.ViewModel.TopBar.ModLists.LoadAsync();
            LibraryWindow.Settle(library.Window);
            var buttonName = library.Find<TextBlock>("TopBar.ModList.Name").Text;

            var button = library.Find<Button>("TopBar.ModList");
            button.Flyout!.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            var menu = ((Control)((Flyout)button.Flyout).Content!).GetVisualDescendants().OfType<Button>().ToList();
            var ids = menu.Select(item => AutomationProperties.GetAutomationId(item)).OfType<string>().ToList();
            // "Default" is current, so it can't be renamed or deleted.
            var disabledIds = menu.Where(item => !item.IsEffectivelyEnabled)
                .Select(item => AutomationProperties.GetAutomationId(item)).OfType<string>().ToList();
            var hunger = menu.Single(item => AutomationProperties.GetAutomationId(item) == "ModList.Load.Hunger");

            // As Button does: the Click event first (which closes the menu), then the command.
            hunger.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            hunger.Command!.Execute(hunger.CommandParameter);
            LibraryWindow.Settle(library.Window);
            var result = (buttonName, ids, disabledIds, button.Flyout.IsOpen, library.ViewModel.TopBar.ModLists.CurrentName);
            library.Window.Close();
            return result;
        });

        await Assert.That(name).IsEqualTo("Default");
        await Assert.That(items).IsEquivalentTo(
            ["ModList.Load.Default", "ModList.Load.Hunger", "ModList.SaveAs", "ModList.New", "ModList.Copy", "ModList.Rename", "ModList.Delete", "ModList.Import", "ModList.Export"],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(disabled).IsEquivalentTo(["ModList.Rename", "ModList.Delete"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(menuOpenAfter).IsFalse();
        await Assert.That(current).IsEqualTo("Hunger");
    }
}