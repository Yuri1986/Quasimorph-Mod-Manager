using QMM.App.ModLists.Models;

namespace QMM.Tests.Unit.ModLists.WhenUsingModListMenu;

/// <summary>
/// Spec "Mod lists": with nothing staged, but mods active in the game that the current list doesn't hold (a clean
/// install's empty "Default", mods changed outside QMM), loading a list first asks whether to save them to the current
/// list, so they are never dropped unasked.
/// </summary>
public class ForActiveModsTheCurrentListDoesntHold : ModListMenuTestBase
{
    [Test]
    public async Task SaveAndSwitch_StoresThemInTheCurrentList_ThenLoadsTheNextList()
    {
        var menu = await Menu(List("Default"), List("Hunger", "ShowHunger"));
        Builder.Dialogs.Answer(OutOfStepListChoice.SaveToList);

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        var question = Builder.Dialogs.Shown.Single();
        await Assert.That(question.Title).IsEqualTo("Save the active mods first?");
        await Assert.That(question.Buttons).IsEquivalentTo(["Save and switch", "Switch without saving", "Cancel"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(StoredNames("Default")).IsEquivalentTo(SavedActive, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(menu.CurrentName).IsEqualTo("Hunger");
        await Assert.That(Library.SavedActiveNames).IsEquivalentTo(["ShowHunger"]);
    }

    [Test]
    public async Task SwitchWithoutSaving_LeavesTheCurrentList_AndLoadsTheNextList()
    {
        var menu = await Menu(List("Default"), List("Hunger", "ShowHunger"));
        Builder.Dialogs.Answer(OutOfStepListChoice.LoadWithoutSaving);

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(StoredNames("Default")).IsEmpty();
        await Assert.That(menu.CurrentName).IsEqualTo("Hunger");
        await Assert.That(Library.SavedActiveNames).IsEquivalentTo(["ShowHunger"]);
    }

    [Test]
    public async Task Cancel_ChangesNothing()
    {
        var menu = await Menu(List("Default"), List("Hunger", "ShowHunger"));
        var saves = Builder.ModLists.SaveCount;

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(Builder.Dialogs.Shown.Count).IsEqualTo(1);
        await Assert.That(Builder.ModLists.SaveCount).IsEqualTo(saves);
        await Assert.That(menu.CurrentName).IsEqualTo("Default");
        await Assert.That(Library.SavedActiveNames).IsEquivalentTo(SavedActive, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
    }

    [Test]
    public async Task OnAFirstStart_PickingTheEmptyDefault_SaveToList_KeepsTheActiveModsAndLoadsNothing()
    {
        var menu = await Menu();
        Builder.Dialogs.Answer("Save to list");

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[0]);

        var question = Builder.Dialogs.Shown.Single();
        await Assert.That(question.Buttons).IsEquivalentTo(["Save to list", "Load list", "Cancel"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(StoredNames("Default")).IsEquivalentTo(SavedActive, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Library.SavedActiveNames).IsEquivalentTo(SavedActive, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
    }

    [Test]
    public async Task OnAFirstStart_PickingTheEmptyDefault_LoadList_MakesEveryModInactive()
    {
        var menu = await Menu();
        Builder.Dialogs.Answer("Load list");

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[0]);

        await Assert.That(StoredNames("Default")).IsEmpty();
        await Assert.That(Library.SavedActiveNames).IsEmpty();
    }

    [Test]
    public async Task TheMissingModsOfTheCurrentList_DontCount_AndAreKeptWhenSaving()
    {
        var menu = await Menu(List("Default", "DoubleBackpackSize", "Gone"), List("Hunger", "ShowHunger"));
        Builder.Dialogs.Answer(OutOfStepListChoice.SaveToList);

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(StoredNames("Default")).IsEquivalentTo([.. SavedActive.Take(1), "Gone", .. SavedActive.Skip(1)], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ACurrentListInStepWithTheGame_AsksNothing_EvenWithMissingMods()
    {
        var menu = await Menu(List("Default", [.. SavedActive, "Gone"]), List("Hunger", "ShowHunger"));

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
        await Assert.That(menu.CurrentName).IsEqualTo("Hunger");
    }
}