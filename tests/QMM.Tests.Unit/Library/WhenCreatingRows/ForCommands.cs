using NSubstitute;

using QMM.App.Library.Abstractions;
using QMM.App.Library.ViewModels;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.Library.WhenCreatingRows;

/// <summary>
/// A row's update commands go to the mod update commands and its Back up to the backup workflow, for the rows its
/// library names; its title and source come from the label formatter.
/// </summary>
public class ForCommands : RowFactoryTestBase
{
    [Test]
    public async Task TheTitleAndSource_AreFormatted()
    {
        var row = CreateFactory().Create(Fixture.Mod("3348894966 Double Backpack Size", "DoubleBackpackSize", new WorkshopModSource(3348894966)), new IdleModRowActions());

        await Assert.That(row.Title).IsEqualTo("Double Backpack Size");
        await Assert.That(row.Source).IsEqualTo("Workshop 3348894966");
    }

    [Test]
    public async Task PinAndUnpin_RunTheUpdateCommands_ForTheRowsMod()
    {
        var mod = Fixture.Mod("Mod", "Mod");
        var row = CreateFactory().Create(mod, new IdleModRowActions());

        await row.PinCommand.ExecuteAsync(null);
        await row.UnpinCommand.ExecuteAsync(null);

        await Updates.Received(1).PinAsync(mod);
        await Updates.Received(1).UnpinAsync(mod);
    }

    [Test]
    public async Task UpdatesRunningWhenTheRowIsCreated_DisableItsUpdateCommands()
    {
        Updates.IsBusy.Returns(true);

        var row = CreateFactory().Create(Fixture.Mod("Mod", "Mod"), new IdleModRowActions());

        await Assert.That(row.AreUpdatesRunning).IsTrue();
    }

    [Test]
    public async Task BackUp_BacksUpTheRowsTheLibraryNames()
    {
        var factory = CreateFactory();
        var actions = Substitute.For<IModRowActions>();
        var row = factory.Create(Fixture.Mod("A", "A"), actions);
        var other = factory.Create(Fixture.Mod("B", "B"), actions);
        actions.RowsToBackUp(row).Returns([row, other]);

        await row.BackUpCommand.ExecuteAsync(null);

        await Assert.That(Backup.Requests.Single().Select(mod => mod.Folder)).IsEquivalentTo(["A", "B"]);
    }

    [Test]
    public async Task TheLoadOrderCommands_GoToTheLibrary()
    {
        var actions = Substitute.For<IModRowActions>();
        ModRowViewModel row = CreateFactory().Create(Fixture.Mod("Mod", "Mod"), actions);

        await row.ToggleActiveCommand.ExecuteAsync(null);
        row.MoveUpCommand.Execute(null);
        row.MoveDownCommand.Execute(null);
        await row.RemoveCommand.ExecuteAsync(null);

        await actions.Received(1).ToggleActiveAsync(row);
        actions.Received(1).MoveUp(row);
        actions.Received(1).MoveDown(row);
        await actions.Received(1).RemoveAsync(row);
    }
}