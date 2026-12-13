using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.ModLists.Services;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.Tests.Unit.ModLists.WhenManagingLists;

/// <summary>
/// <see cref="ModListSession" /> renames and deletes lists, refuses to change "Default", and reads the file before
/// either so it never writes over lists it hasn't read.
/// </summary>
public class ForTheSession
{
    private readonly IModListStore _store = Substitute.For<IModListStore>();

    private ModListSession Session(string? current, params string[] names)
    {
        var document = new ModListsDocument(current, [.. names.Select(name => new ModList(name, [new ModListEntry(name + "Mod")]))]);
        _store.LoadAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ModListsLoadResult(document, ModListsLoadStatus.Loaded, null)));
        return new ModListSession(_store, NullLogger<ModListSession>.Instance);
    }

    [Test]
    [Arguments("Default")]
    [Arguments("DEFAULT")]
    public async Task Default_IsProtected_IgnoringCase(string name)
    {
        using var session = Session("Default", "Default");

        await Assert.That(session.IsProtected(name)).IsTrue();
        await Assert.That(session.IsProtected("Defaults")).IsFalse();
        await Assert.That(() => session.RenameAsync(name, "Other")).Throws<ArgumentException>();
        await Assert.That(() => session.DeleteAsync(name)).Throws<ArgumentException>();
        await _store.DidNotReceive().SaveAsync(Arg.Any<ModListsDocument>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Rename_BeforeTheRead_ReadsFirst_AndKeepsTheOtherLists()
    {
        using var session = Session("A", "A", "Default");

        await session.RenameAsync("a", " B ");

        await _store.Received(1).SaveAsync(
            Arg.Is<ModListsDocument>(document => document.Current == "B"
                && document.Lists.Count == 2 && document.Lists[0].Name == "B" && document.Lists[1].Name == "Default"
                && document.Lists[0].Mods[0].UniqueModName == "AMod"),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Rename_OfAListThatIsntCurrent_KeepsTheCurrentList()
    {
        using var session = Session("Default", "A", "Default");

        await session.RenameAsync("A", "B");

        await Assert.That(session.Current).IsEqualTo("Default");
    }

    [Test]
    public async Task Rename_ToAnotherListsName_IsRefused()
    {
        using var session = Session("A", "A", "B");

        await Assert.That(() => session.RenameAsync("A", "b")).Throws<ArgumentException>();
        await Assert.That(session.Lists.Select(list => list.Name)).IsEquivalentTo(["A", "B", "Default"]);
    }

    [Test]
    public async Task Delete_OfTheCurrentList_MakesDefaultCurrent()
    {
        using var session = Session("A", "default", "A");

        await session.DeleteAsync("A");

        await Assert.That(session.Lists.Select(list => list.Name)).IsEquivalentTo(["default"]);
        await Assert.That(session.Current).IsEqualTo("default");
    }

    [Test]
    public async Task Delete_OfTheCurrentList_InAFileWithoutDefault_MakesTheEmptyDefaultCurrent()
    {
        using var session = Session("A", "A", "B");

        await session.DeleteAsync("A");

        await Assert.That(session.Lists.Select(list => list.Name)).IsEquivalentTo(["B", "Default"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(session.Current).IsEqualTo("Default");
        await Assert.That(session.CurrentList!.Mods).IsEmpty();
    }

    [Test]
    public async Task TheRead_OfAFileWithoutDefault_AddsAnEmptyDefault_KeepsTheCurrentList_AndSaves()
    {
        using var session = Session("A", "A", "B");

        await session.LoadAsync();

        await Assert.That(session.Lists.Select(list => list.Name)).IsEquivalentTo(["A", "B", "Default"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(session.Find("Default")!.Mods).IsEmpty();
        await Assert.That(session.Current).IsEqualTo("A");
        await _store.Received(1).SaveAsync(
            Arg.Is<ModListsDocument>(document => document.Current == "A" && document.Lists.Count == 3),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task TheRead_OfAFileWithDefault_SavesNothing()
    {
        using var session = Session("A", "A", "Default");

        await session.LoadAsync();

        await _store.DidNotReceive().SaveAsync(Arg.Any<ModListsDocument>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Delete_OfAnotherList_KeepsTheCurrentList()
    {
        using var session = Session("B", "A", "B");

        await session.DeleteAsync("A");

        await Assert.That(session.Current).IsEqualTo("B");
    }

    [Test]
    public async Task Delete_OfAMissingList_IsRefused()
    {
        using var session = Session("A", "A");

        await Assert.That(() => session.DeleteAsync("Z")).Throws<ArgumentException>();
    }
}