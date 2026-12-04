using QMM.Core.Queue.Models;

namespace QMM.Tests.Unit.ModLists.WhenUsingModListMenu;

/// <summary>
/// Spec "Mod lists": loading a list stages its mods as the Active list, makes it current, and offers to queue the
/// mods that aren't installed.
/// </summary>
public class ForLoadingAList : ModListMenuTestBase
{
    [Test]
    public async Task ItsModsBecomeTheActiveList_AsAStagedChange()
    {
        var menu = await Menu(List("Default", SavedActive), List("Hunger", "ShowHunger", "DoubleBackpackSize"));

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(Library.ActiveNames).IsEquivalentTo(["ShowHunger", "DoubleBackpackSize"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Library.HasChanges).IsTrue();
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(menu.CurrentName).IsEqualTo("Hunger");
        await Assert.That(menu.Lists.Single(item => item.IsCurrent).Name).IsEqualTo("Hunger");
        await Assert.That(Builder.ModLists.Document.Current).IsEqualTo("Hunger");
        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task MissingMods_AreOfferedForTheQueue()
    {
        var menu = await Menu(List("Default", SavedActive), new("Shared",
        [
            new("DoubleBackpackSize"),
            new("Gone", "Gone mod", WorkshopId: 123),
            new("Tabs", "Sort to tabs", GitHubRepository: "owner/tabs"),
            new("Manual", "Hand made"),
        ]));
        Builder.Dialogs.Answer(true);

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        var dialog = Builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Message).Contains("3 mods of “Shared” aren't installed");
        await Assert.That(dialog.Message).Contains("Gone mod (Workshop 123)");
        await Assert.That(dialog.Message).Contains("Hand made (installed by hand, QMM can't download it)");
        await Assert.That(dialog.Message).Contains("Queue the 2 QMM can download?");
        var inputs = Builder.AddToQueue.Inputs.Single();
        await Assert.That(inputs.Select(input => input.Kind)).IsEquivalentTo([ModInputKind.Workshop, ModInputKind.GitHub]);
        await Assert.That(inputs[0].WorkshopId).IsEqualTo(123UL);
    }

    [Test]
    public async Task NotNow_QueuesNothing()
    {
        var menu = await Menu(List("Default", SavedActive), new("Shared", [new("Gone", WorkshopId: 123)]));

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(Builder.AddToQueue.AddCalls).IsEqualTo(0);
    }

    [Test]
    public async Task OnlyHandMadeMissingMods_AreJustListed()
    {
        var menu = await Menu(List("Default", SavedActive), List("Shared", "Manual"));

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(Builder.Dialogs.Shown.Single().Kind).IsEqualTo(App.Dialogs.Models.DialogKind.Information);
        await Assert.That(Builder.AddToQueue.AddCalls).IsEqualTo(0);
    }

    [Test]
    public async Task Restore_GoesBackToTheSavedOrder()
    {
        var menu = await Menu(List("Default", SavedActive), List("Hunger", "ShowHunger"));
        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        Library.RestoreCommand.Execute(null);

        await Assert.That(Library.ActiveNames).IsEquivalentTo(SavedActive, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }
}