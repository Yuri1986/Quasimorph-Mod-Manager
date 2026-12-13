using NSubstitute;

using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.Models;
using QMM.App.Operations.Models;
using QMM.Core.ModLists.Models;
using QMM.Core.Queue.Models;

namespace QMM.Tests.Unit.ModLists.WhenUsingModListMenu;

/// <summary>
/// Spec "Mod lists": loading a list makes its mods the Active list, makes it current, applies it to the game (issue
/// #174), and offers to queue the mods that aren't installed. Changes not applied yet are applied or discarded first.
/// </summary>
public class ForLoadingAList : ModListMenuTestBase
{
    [Test]
    public async Task ItsModsBecomeTheActiveList_AppliedToTheGame()
    {
        var menu = await Menu(List("Default", SavedActive), List("Hunger", "ShowHunger", "DoubleBackpackSize"));

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(Library.ActiveNames).IsEquivalentTo(["ShowHunger", "DoubleBackpackSize"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Library.SavedActiveNames).IsEquivalentTo(["ShowHunger", "DoubleBackpackSize"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Library.HasChanges).IsFalse();
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(1);
        await Assert.That(menu.CurrentName).IsEqualTo("Hunger");
        await Assert.That(menu.Lists.Single(item => item.IsCurrent).Name).IsEqualTo("Hunger");
        await Assert.That(Builder.ModLists.Document.Current).IsEqualTo("Hunger");
        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task ApplyingIt_KeepsItsModsThatArentInstalled()
    {
        var menu = await Menu(List("Default", SavedActive), List("Shared", "ShowHunger", "Gone", "DoubleBackpackSize"));

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(1);
        await Assert.That(StoredNames("Shared")).IsEquivalentTo(["ShowHunger", "Gone", "DoubleBackpackSize"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ApplyingIt_LeavesItAsStored_WhenTheCurrentNameDiffersOnlyInCase()
    {
        // The menu compared the current name with exact case, so the list just loaded counted as another list and was
        // written again from the load order. List names compare ignoring case everywhere (ModList.NameComparer).
        var shared = List("Shared", "ShowHunger", "Gone");
        var session = Substitute.For<IModListSession>();
        session.Lists.Returns([shared]);
        session.Current.Returns("shared");
        session.Find(Arg.Any<string>()).Returns(shared);
        session.CurrentName.Returns("shared");
        session.CurrentList.Returns(shared);
        Library = await RefreshedLibrary(Fixture.ExistingInstall());
        var menu = Builder.BuildModLists(Library, session);
        Builder.Dialogs.Answer(OutOfStepListChoice.LoadWithoutSaving);

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[0]);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(1);
        await session.DidNotReceive().PutAsCurrentAsync(Arg.Any<ModList>(), Arg.Any<CancellationToken>());
        await session.DidNotReceive().PutAsync(Arg.Any<ModList>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task WhenTheGuardRefusesTheWrite_TheListStaysStagedAndCurrent()
    {
        var menu = await Menu(List("Default", SavedActive), List("Hunger", "ShowHunger"));
        Builder.Guard.Decision = GuardDecision.Refused;

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(Library.ActiveNames).IsEquivalentTo(["ShowHunger"]);
        await Assert.That(Library.HasChanges).IsTrue();
        await Assert.That(menu.CurrentName).IsEqualTo("Hunger");
    }

    [Test]
    public async Task ChangesNotApplied_AreAppliedToTheCurrentListFirst_WhenChosen()
    {
        var menu = await Menu(List("Default", SavedActive), List("Hunger", "ShowHunger"));
        await Library.ToggleActiveAsync(Row(Library, "ShowHunger"));
        Builder.Dialogs.Answer(ListSwitchChoice.ApplyAndSwitch);

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        var dialog = Builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Message).Contains("1 change that aren't applied");
        await Assert.That(dialog.Message).Contains("Apply them to “Default” before switching to “Hunger”");
        await Assert.That(StoredNames("Default")).IsEquivalentTo([.. SavedActive, "ShowHunger"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(2);
        await Assert.That(Library.SavedActiveNames).IsEquivalentTo(["ShowHunger"]);
        await Assert.That(menu.CurrentName).IsEqualTo("Hunger");
    }

    [Test]
    public async Task ChangesNotApplied_AreDropped_WhenDiscardIsChosen()
    {
        var menu = await Menu(List("Default", SavedActive), List("Hunger", "ShowHunger"));
        await Library.ToggleActiveAsync(Row(Library, "ShowHunger"));
        Builder.Dialogs.Answer(ListSwitchChoice.DiscardAndSwitch);

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(StoredNames("Default")).IsEquivalentTo(SavedActive, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(1);
        await Assert.That(Library.SavedActiveNames).IsEquivalentTo(["ShowHunger"]);
        await Assert.That(menu.CurrentName).IsEqualTo("Hunger");
    }

    [Test]
    public async Task Cancel_KeepsTheChangesAndTheCurrentList()
    {
        var menu = await Menu(List("Default", SavedActive), List("Hunger", "ShowHunger"));
        await Library.ToggleActiveAsync(Row(Library, "ShowHunger"));
        Builder.Dialogs.Answer(ListSwitchChoice.Cancel);

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(Library.ActiveNames).IsEquivalentTo([.. SavedActive, "ShowHunger"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(menu.CurrentName).IsEqualTo("Default");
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
        Builder.Dialogs.Answer(MissingModsChoice.QueueForDownload);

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
    public async Task DiscardChanges_AfterARefusedWrite_GoesBackToTheAppliedOrder()
    {
        var menu = await Menu(List("Default", SavedActive), List("Hunger", "ShowHunger"));
        Builder.Guard.Decision = GuardDecision.Refused;
        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        Library.RestoreCommand.Execute(null);

        await Assert.That(Library.ActiveNames).IsEquivalentTo(SavedActive, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }
}