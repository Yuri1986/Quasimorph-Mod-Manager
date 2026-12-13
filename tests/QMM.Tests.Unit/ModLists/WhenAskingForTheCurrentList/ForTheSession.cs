using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.ModLists.Services;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.Tests.Unit.ModLists.WhenAskingForTheCurrentList;

/// <summary>
/// <see cref="ModListSession" /> is the one home of the current list's name and of the stored current list; once the
/// lists were read, some list is always current.
/// </summary>
public class ForTheSession
{
    private readonly IModListStore _store = Substitute.For<IModListStore>();

    private async Task<ModListSession> LoadedSession(string? current, params string[] names)
    {
        var document = new ModListsDocument(current, [.. names.Select(name => new ModList(name, [new ModListEntry(name + "Mod")]))]);
        _store.LoadAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ModListsLoadResult(document, ModListsLoadStatus.Loaded, null)));
        var session = new ModListSession(_store, NullLogger<ModListSession>.Instance);
        await session.LoadAsync();
        return session;
    }

    [Test]
    public async Task BeforeTheRead_TheNameIsDefault_AndThereIsNoList()
    {
        using var session = new ModListSession(_store, NullLogger<ModListSession>.Instance);

        await Assert.That(session.CurrentName).IsEqualTo("Default");
        await Assert.That(session.CurrentList).IsNull();
    }

    [Test]
    public async Task WithNoCurrentList_DefaultBecomesCurrent()
    {
        using var session = await LoadedSession(null, "Mine", "Default");

        await Assert.That(session.Current).IsEqualTo("Default");
        await Assert.That(session.CurrentList).IsSameReferenceAs(session.Lists[1]);
    }

    [Test]
    public async Task WithACurrentNameThatNoStoredListHas_DefaultBecomesCurrent()
    {
        using var session = await LoadedSession("Gone", "Mine", "default");

        await Assert.That(session.Current).IsEqualTo("default");
        await Assert.That(session.CurrentList).IsSameReferenceAs(session.Lists[1]);
    }

    [Test]
    public async Task WithAStoredCurrentList_TheNameAndTheListAreThatList()
    {
        using var session = await LoadedSession("mine", "Default", "Mine");

        await Assert.That(session.CurrentName).IsEqualTo("mine");
        await Assert.That(session.CurrentList).IsSameReferenceAs(session.Lists[1]);
    }
}