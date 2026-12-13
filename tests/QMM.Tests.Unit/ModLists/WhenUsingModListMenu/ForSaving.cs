using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.Dialogs.Models;
using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.Services;
using QMM.App.ModLists.ViewModels;
using QMM.Core.ModLists.Models;

namespace QMM.Tests.Unit.ModLists.WhenUsingModListMenu;

/// <summary>
/// Spec "Mod lists": Save writes the current list too (the empty "Default" of a first start the first time), and Save current as new
/// list... names the Active list, makes it current and saves it to the game.
/// </summary>
public class ForSaving : ModListMenuTestBase
{
    [Test]
    public async Task AFirstStart_CreatesAnEmptyDefault_WhichTheFirstSaveFills()
    {
        var menu = await Menu();
        await Assert.That(menu.HasLists).IsTrue();
        await Assert.That(menu.CurrentName).IsEqualTo("Default");
        await Assert.That(Builder.ModLists.Document.Current).IsEqualTo("Default");
        await Assert.That(StoredNames("Default")).IsEmpty();
        await Assert.That(menu.Lists.Single().CountText).IsEqualTo("0 mods");

        await Row(Library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);
        await Library.SaveCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModLists.Document.Current).IsEqualTo("Default");
        await Assert.That(StoredNames("Default")).IsEquivalentTo([.. SavedActive, "ShowHunger"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(menu.Lists.Single().CountText).IsEqualTo("4 mods");
    }

    [Test]
    public async Task Save_WritesTheCurrentList_AndLeavesTheOthers()
    {
        var menu = await Menu(List("Hunger", "ShowHunger"), List("Default", SavedActive));

        await Row(Library, "3348894966 Double Backpack Size").ToggleActiveCommand.ExecuteAsync(null);
        await Library.SaveCommand.ExecuteAsync(null);

        await Assert.That(StoredNames("Hunger")).IsEquivalentTo(["Crynano_ModConfigMenu", "blvcknwh1te_QM_MCM_IngameMenu"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(StoredNames("Default")).IsEquivalentTo(SavedActive, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(menu.CurrentName).IsEqualTo("Hunger");
    }

    [Test]
    public async Task AnEditStagedWhileSaving_StaysOutOfTheCurrentList()
    {
        await Menu(List("Default", SavedActive));
        await Row(Library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);
        Builder.ModPrefs.DuringNextUpdate = () => Row(Library, "3348894966 Double Backpack Size").ToggleActiveCommand.Execute(null);

        await Library.SaveCommand.ExecuteAsync(null);

        await Assert.That(Library.HasChanges).IsTrue();
        await Assert.That(Library.ActiveNames).DoesNotContain("DoubleBackpackSize");
        await Assert.That(StoredNames("Default")).IsEquivalentTo([.. SavedActive, "ShowHunger"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task SaveAs_AddsTheListAndSavesToTheGame()
    {
        var menu = await Menu(List("Default", SavedActive));
        await Row(Library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);
        Builder.Dialogs.AnswerDialog<ModListNameViewModel>(dialog =>
        {
            dialog.Name = "With hunger";
            return dialog.Error is null ? dialog.Name : null;
        });

        await menu.SaveAsCommand.ExecuteAsync(null);

        await Assert.That(menu.CurrentName).IsEqualTo("With hunger");
        await Assert.That(Builder.ModLists.SaveCount).IsEqualTo(1);
        await Assert.That(Builder.ModLists.Document.Current).IsEqualTo("With hunger");
        await Assert.That(StoredNames("With hunger")).IsEquivalentTo([.. SavedActive, "ShowHunger"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(StoredNames("Default")).DoesNotContain("ShowHunger");
        await Assert.That(Library.HasChanges).IsFalse();
        await Assert.That(Builder.ModPrefs.Current!.Disabled).IsEmpty();
    }

    [Test]
    public async Task SaveAs_Cancelled_ChangesNothing()
    {
        var menu = await Menu(List("Default", SavedActive));

        await menu.SaveAsCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModLists.SaveCount).IsEqualTo(0);
        await Assert.That(menu.Lists.Count).IsEqualTo(1);
    }

    [Test]
    public async Task AListsFileThatCantBeWritten_ShowsAnError()
    {
        var menu = await Menu(List("Default", SavedActive));
        Builder.ModLists.Failure = new IOException("disk full");
        Builder.Dialogs.Answer("New");

        await menu.SaveAsCommand.ExecuteAsync(null);

        var dialog = Builder.Dialogs.Shown[^1];
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Message).IsEqualTo("disk full");
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
    }

    [Test]
    public async Task Save_WhenWritingTheListThrowsAtOnce_ShowsAnErrorInsteadOfCrashing()
    {
        var session = Substitute.For<IModListSession>();
        session.Lists.Returns([]);
        session.Current.Returns((string?)null);
        session.CurrentName.Returns("Default");
        session.PutAsCurrentAsync(Arg.Any<ModList>(), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new IOException("disk full"));
        Library = await RefreshedLibrary(Fixture.ExistingInstall());
        Builder.BuildModLists(Library, session);

        await Row(Library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);
        await Library.SaveCommand.ExecuteAsync(null);

        var dialog = Builder.Dialogs.Shown[^1];
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo("Can't save the mod lists");
        await Assert.That(dialog.Message).IsEqualTo("disk full");
    }

    [Test]
    public async Task Save_WhenWritingTheListFailsUnexpectedly_DoesNotEndTheApp()
    {
        var session = Substitute.For<IModListSession>();
        session.Lists.Returns([]);
        session.Current.Returns((string?)null);
        session.CurrentName.Returns("Default");
        session.PutAsCurrentAsync(Arg.Any<ModList>(), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new InvalidOperationException("unexpected"));
        var logger = new FakeLogger<CurrentListSync>();
        Library = await RefreshedLibrary(Fixture.ExistingInstall());
        Builder.BuildModLists(Library, session, syncLogger: logger);

        await Row(Library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);
        await Library.SaveCommand.ExecuteAsync(null);

        // Before the fix the exception left the async event handler and ended the process. It is logged, not shown.
        await Assert.That(Library.HasChanges).IsFalse();
        await Assert.That(logger.LatestRecord.Level).IsEqualTo(LogLevel.Error);
        await Assert.That(logger.LatestRecord.Exception).IsTypeOf<InvalidOperationException>();
        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
    }
}