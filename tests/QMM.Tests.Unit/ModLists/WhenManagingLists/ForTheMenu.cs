using QMM.App.ModLists.Models;
using QMM.App.ModLists.ViewModels;

namespace QMM.Tests.Unit.ModLists.WhenManagingLists;

/// <summary>
/// Spec "Mod lists" (issue 141): New empty list..., Copy current list, Rename current list... and Delete current
/// list..., with "Default" protected against renaming and deleting.
/// </summary>
public class ForTheMenu : ModListMenuTestBase
{
    [Test]
    public async Task NewEmptyList_MakesEveryModInactive_AndBecomesCurrent()
    {
        var menu = await Menu(List("Default", SavedActive));
        Builder.Dialogs.AnswerDialog<ModListNameViewModel>(dialog =>
        {
            dialog.Name = " Clean ";
            return dialog.Error is null ? dialog.Name.Trim() : null;
        });

        await menu.NewCommand.ExecuteAsync(null);

        await Assert.That(menu.CurrentName).IsEqualTo("Clean");
        await Assert.That(StoredNames("Clean")).IsEmpty();
        await Assert.That(StoredNames("Default")).IsEquivalentTo(SavedActive, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Library.ActiveNames).IsEmpty();
        await Assert.That(Library.HasChanges).IsFalse();
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(1);
        await Assert.That(Library.SavedActiveNames).IsEmpty();
    }

    [Test]
    public async Task NewEmptyList_RefusesATakenName()
    {
        var menu = await Menu(List("Default", SavedActive));
        string? error = null;
        Builder.Dialogs.AnswerDialog<ModListNameViewModel>(dialog =>
        {
            dialog.Name = "default";
            error = dialog.Error;
            return null;
        });

        await menu.NewCommand.ExecuteAsync(null);

        await Assert.That(error).IsEqualTo("A list with this name already exists.");
        await Assert.That(Builder.ModLists.SaveCount).IsEqualTo(0);
        await Assert.That(Library.HasChanges).IsFalse();
    }

    [Test]
    public async Task NewEmptyList_Cancelled_ChangesNothing()
    {
        var menu = await Menu(List("Default", SavedActive));

        await menu.NewCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModLists.SaveCount).IsEqualTo(0);
        await Assert.That(Library.ActiveNames).IsEquivalentTo(SavedActive, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task Copy_AddsTheListWithCopyAppended_AndMakesItCurrent()
    {
        var menu = await Menu(List("Hunger", "ShowHunger"), List("Default", SavedActive));

        await menu.CopyCommand.ExecuteAsync(null);

        await Assert.That(menu.CurrentName).IsEqualTo("Hunger_Copy");
        await Assert.That(StoredNames("Hunger_Copy")).IsEquivalentTo(["ShowHunger"]);
        await Assert.That(StoredNames("Hunger")).IsEquivalentTo(["ShowHunger"]);
        await Assert.That(Library.HasChanges).IsFalse();
    }

    [Test]
    public async Task Copy_OfAListWhoseCopyExists_IsNumbered()
    {
        var menu = await Menu(List("Default", SavedActive), List("Default_Copy"));

        await menu.CopyCommand.ExecuteAsync(null);

        await Assert.That(menu.CurrentName).IsEqualTo("Default_Copy (2)");
        await Assert.That(StoredNames("Default_Copy (2)")).IsEquivalentTo(SavedActive, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task OnAFirstStart_TheEmptyDefault_CanBeCopied_ButNotRenamedOrDeleted()
    {
        var menu = await Menu();

        await Assert.That(menu.NewCommand.CanExecute(null)).IsTrue();
        await Assert.That(menu.CopyCommand.CanExecute(null)).IsTrue();
        await Assert.That(menu.RenameCommand.CanExecute(null)).IsFalse();
        await Assert.That(menu.DeleteCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task Default_CanBeCopied_ButNotRenamedOrDeleted()
    {
        var menu = await Menu(List("default", SavedActive), List("Hunger", "ShowHunger"));

        await Assert.That(menu.CopyCommand.CanExecute(null)).IsTrue();
        await Assert.That(menu.RenameCommand.CanExecute(null)).IsFalse();
        await Assert.That(menu.DeleteCommand.CanExecute(null)).IsFalse();

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(menu.RenameCommand.CanExecute(null)).IsTrue();
        await Assert.That(menu.DeleteCommand.CanExecute(null)).IsTrue();
    }

    [Test]
    public async Task Rename_ChangesTheName_AndKeepsTheModsAndTheCurrentList()
    {
        var menu = await Menu(List("Hunger", "ShowHunger"), List("Default", SavedActive));
        IReadOnlyList<string>? suggested = null;
        Builder.Dialogs.AnswerDialog<ModListNameViewModel>(dialog =>
        {
            suggested = [dialog.Name, dialog.Prompt.Heading];
            dialog.Name = "Starving";
            return dialog.Name;
        });

        await menu.RenameCommand.ExecuteAsync(null);

        await Assert.That(suggested).IsEquivalentTo(["Hunger", "Rename “Hunger”"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(menu.CurrentName).IsEqualTo("Starving");
        await Assert.That(StoredNames("Starving")).IsEquivalentTo(["ShowHunger"]);
        await Assert.That(menu.Lists.Select(item => item.Name)).IsEquivalentTo(["Starving", "Default"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task Rename_ToTheNameOfAnotherList_IsRefused_ButAChangeOfCaseIsNot()
    {
        var menu = await Menu(List("Hunger", "ShowHunger"), List("Default", SavedActive));
        var errors = new List<string?>();
        Builder.Dialogs.AnswerDialog<ModListNameViewModel>(dialog =>
        {
            dialog.Name = "DEFAULT";
            errors.Add(dialog.Error);
            dialog.Name = "hunger";
            errors.Add(dialog.Error);
            return dialog.Name;
        });

        await menu.RenameCommand.ExecuteAsync(null);

        await Assert.That(errors).IsEquivalentTo(["A list with this name already exists.", null], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(menu.CurrentName).IsEqualTo("hunger");
    }

    [Test]
    public async Task Delete_AfterConfirming_RemovesTheList_AndLoadsDefault()
    {
        var menu = await Menu(List("Hunger", "ShowHunger"), List("Default", "DoubleBackpackSize"));
        Builder.Dialogs.Answer(true);

        await menu.DeleteCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown.Single().Message).Contains("Delete the mod list “Hunger”?");
        await Assert.That(menu.Lists.Select(item => item.Name)).IsEquivalentTo(["Default"]);
        await Assert.That(menu.CurrentName).IsEqualTo("Default");
        await Assert.That(Builder.ModLists.Document.Current).IsEqualTo("Default");
        await Assert.That(Library.ActiveNames).IsEquivalentTo(["DoubleBackpackSize"]);
        await Assert.That(Library.HasChanges).IsFalse();
        await Assert.That(Library.SavedActiveNames).IsEquivalentTo(["DoubleBackpackSize"]);
    }

    [Test]
    public async Task NewEmptyList_WithChangesNotApplied_AsksFirst_AndCancelCreatesNothing()
    {
        var menu = await Menu(List("Default", SavedActive));
        await Library.ToggleActiveAsync(Row(Library, "ShowHunger"));
        Builder.Dialogs.AnswerDialog<ModListNameViewModel>(_ => "Clean").Answer(ListSwitchChoice.Cancel);

        await menu.NewCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown[^1].Message).Contains("before switching to “Clean”");
        await Assert.That(menu.Lists.Select(item => item.Name)).IsEquivalentTo(["Default"]);
        await Assert.That(Library.ActiveNames).Contains("ShowHunger");
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
    }

    [Test]
    public async Task Delete_WithChangesNotApplied_SaysTheyAreDiscarded()
    {
        var menu = await Menu(List("Hunger", "ShowHunger"), List("Default", "DoubleBackpackSize"));
        await Library.ToggleActiveAsync(Row(Library, "blvcknwh1te_QM_MCM_IngameMenu"));
        Builder.Dialogs.Answer(true);

        await menu.DeleteCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown.Single().Message).Contains("changes not applied yet are discarded");
        await Assert.That(Library.SavedActiveNames).IsEquivalentTo(["DoubleBackpackSize"]);
        await Assert.That(Library.HasChanges).IsFalse();
    }

    [Test]
    public async Task Delete_WithListsSavedBeforeDefaultExisted_LoadsTheEmptyDefaultCreatedAtTheRead()
    {
        var menu = await Menu(List("Hunger", "ShowHunger"));
        await Assert.That(menu.Lists.Select(list => list.Name)).IsEquivalentTo(["Hunger", "Default"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(menu.CurrentName).IsEqualTo("Hunger");
        Builder.Dialogs.Answer(true);

        await menu.DeleteCommand.ExecuteAsync(null);

        await Assert.That(menu.Lists.Single().Name).IsEqualTo("Default");
        await Assert.That(menu.CurrentName).IsEqualTo("Default");
        await Assert.That(Builder.ModLists.Document.Current).IsEqualTo("Default");
        await Assert.That(StoredNames("Default")).IsEmpty();
        await Assert.That(Library.ActiveNames).IsEmpty();
        await Assert.That(Library.HasChanges).IsFalse();
    }

    [Test]
    public async Task Delete_Cancelled_KeepsTheList()
    {
        var menu = await Menu(List("Hunger", "ShowHunger"), List("Default", SavedActive));
        Builder.Dialogs.Answer(false);

        await menu.DeleteCommand.ExecuteAsync(null);

        await Assert.That(menu.Lists.Count).IsEqualTo(2);
        await Assert.That(menu.CurrentName).IsEqualTo("Hunger");
        await Assert.That(Builder.ModLists.SaveCount).IsEqualTo(0);
    }
}