using NSubstitute;

using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.ViewModels;
using QMM.App.Shell.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.Tests.Unit.ModLists.WhenUsingModListMenu;

/// <summary>
/// The menu shows the saved lists with the current one checked, and its commands run the workflows when the workflow
/// says they are available.
/// </summary>
public class ForCommandAvailability
{
    private readonly IModListSession _session = Substitute.For<IModListSession>();
    private readonly IModListSwitchWorkflow _workflow = Substitute.For<IModListSwitchWorkflow>();

    public ForCommandAvailability()
    {
        _session.Lists.Returns([new ModList("Default", []), new ModList("Mine", [])]);
        _session.Current.Returns("Mine");
        _workflow.CurrentName.Returns("Mine");
    }

    private ModListMenuViewModel Menu() => new(_session, _workflow, Substitute.For<IStatusNotes>());

    [Test]
    public async Task TheListsAreShown_WithTheCurrentOneChecked()
    {
        using var menu = Menu();

        await Assert.That(menu.Lists.Select(item => item.Name)).IsEquivalentTo(["Default", "Mine"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(menu.Lists.Select(item => item.IsCurrent)).IsEquivalentTo([false, true], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(menu.CurrentName).IsEqualTo("Mine");
    }

    [Test]
    public async Task CopyRenameAndDelete_FollowTheWorkflow_WhenTheListsChange()
    {
        using var menu = Menu();
        await Assert.That(menu.CopyCommand.CanExecute(null)).IsFalse();
        await Assert.That(menu.RenameCommand.CanExecute(null)).IsFalse();

        _workflow.HasCurrentList.Returns(true);
        _workflow.CanChangeCurrentList.Returns(true);
        _session.Changed += Raise.Event();

        await Assert.That(menu.CopyCommand.CanExecute(null)).IsTrue();
        await Assert.That(menu.RenameCommand.CanExecute(null)).IsTrue();
        await Assert.That(menu.DeleteCommand.CanExecute(null)).IsTrue();
    }

    [Test]
    public async Task ALoadedItem_LoadsTheListOfItsName()
    {
        using var menu = Menu();

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[0]);

        await _workflow.Received(1).LoadAsync("Default");
    }
}